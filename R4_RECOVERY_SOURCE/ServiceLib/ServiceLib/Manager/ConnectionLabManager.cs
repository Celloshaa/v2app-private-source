using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Handler.Builder;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Services;

namespace ServiceLib.Manager;

public sealed class ConnectionLabManager
{
	internal sealed record AutoDirectSettingsState(bool RouteOnly, bool EnableIPv6Address);

	public const string SlipNetNativeStrategyId = "builtin:slipnet:native:v1";

	public const string DirectIpv4NormalStrategyId = "builtin:direct:ipv6off:normal:v1";

	public const string DirectIpv6NormalStrategyId = "builtin:direct:ipv6on:normal:v1";

	public const string DirectIpv4RouteOnlyStrategyId = "builtin:direct:ipv6off:routeonly:v1";

	public const string DirectIpv6RouteOnlyStrategyId = "builtin:direct:ipv6on:routeonly:v1";

	public static readonly TimeSpan PairTimeout = TimeSpan.FromSeconds(5L);

	private const string AutoDirectSettingsStateFileName = "connection-lab-auto-direct-settings.json";

	private static readonly Lazy<ConnectionLabManager> LazyInstance = new Lazy<ConnectionLabManager>(() => new ConnectionLabManager());

	private readonly ConcurrentDictionary<string, ConnectionLabPairResult> _results = new ConcurrentDictionary<string, ConnectionLabPairResult>(StringComparer.Ordinal);

	public static ConnectionLabManager Instance => LazyInstance.Value;

	private ConnectionLabManager()
	{
	}

	public IReadOnlyDictionary<string, ConnectionLabPairResult> ResultSnapshot()
	{
		return new Dictionary<string, ConnectionLabPairResult>(_results, StringComparer.Ordinal);
	}

	public ConnectionLabPairResult? GetResult(string nodeId, string strategyId)
	{
		if (!_results.TryGetValue(ConnectionLabPairResult.MakeKey(nodeId, strategyId), out ConnectionLabPairResult value))
		{
			return null;
		}
		return value;
	}

	public IReadOnlyList<ConnectionLabNodeItem> BuildMatrix(IEnumerable<ProfileItem> nodes)
	{
		return BuildMatrix(nodes, ResultSnapshot());
	}

	internal static IReadOnlyList<ConnectionLabNodeItem> BuildMatrix(IEnumerable<ProfileItem> nodes, IReadOnlyDictionary<string, ConnectionLabPairResult>? results)
	{
		return (from node in nodes.Where((ProfileItem node) => !node.IndexId.IsNullOrEmpty()).OrderBy<ProfileItem, string>((ProfileItem node) => node.Remarks, StringComparer.OrdinalIgnoreCase)
			select BuildNode(node, results)).ToList();
	}

	public async Task<IReadOnlyList<ConnectionLabNodeItem>> LoadMatrixAsync()
	{
		List<ProfileItem> nodes = (await AppManager.Instance.ProfileItems(string.Empty)) ?? new List<ProfileItem>();
		return BuildMatrix(nodes);
	}

	public async Task<ConnectionLabRunResult> RunAllAsync(CancellationToken cancellationToken, IProgress<ConnectionLabProgressUpdate>? progress = null)
	{
		List<ProfileItem> nodes = (await AppManager.Instance.ProfileItems(string.Empty)) ?? new List<ProfileItem>();
		return await RunAllAsync(nodes, cancellationToken, progress);
	}

	public async Task<ConnectionLabRunResult> RunAllAsync(IEnumerable<ProfileItem> nodes, CancellationToken cancellationToken, IProgress<ConnectionLabProgressUpdate>? progress = null)
	{
		List<(ProfileItem, ConnectionLabStrategyItem)> pairs = nodes.Where((ProfileItem x) => !x.IndexId.IsNullOrEmpty()).ToList().SelectMany((ProfileItem node) => from strategy in BuildPhase1Strategies(node)
			select (Node: node, Strategy: strategy))
			.ToList();
		return await RunPairsAsync(pairs, cancellationToken, progress);
	}

	public async Task<ConnectionLabRunResult> RunNodeAsync(ProfileItem node, CancellationToken cancellationToken, IProgress<ConnectionLabProgressUpdate>? progress = null)
	{
		List<(ProfileItem, ConnectionLabStrategyItem)> pairs = (from strategy in BuildPhase1Strategies(node)
			select (Node: node, Strategy: strategy)).ToList();
		return await RunPairsAsync(pairs, cancellationToken, progress);
	}

	public async Task<ConnectionLabPairResult> RunPairAsync(ProfileItem node, string strategyId, CancellationToken cancellationToken, IProgress<ConnectionLabProgressUpdate>? progress = null)
	{
		ConnectionLabStrategyItem item = BuildPhase1Strategies(node).FirstOrDefault((ConnectionLabStrategyItem x) => x.StrategyId == strategyId) ?? throw new InvalidOperationException("This connection condition is not available for this configuration.");
		return (await RunPairsAsync(new global::_003C_003Ez__ReadOnlySingleElementList<(ProfileItem, ConnectionLabStrategyItem)>((node, item)), cancellationToken, progress)).Results.Single();
	}

	public async Task<(bool Success, string Message)> ConnectPairAsync(string nodeId, string strategyId)
	{
		ProfileItem node = await AppManager.Instance.GetProfileItem(nodeId);
		if (node == null)
		{
			return (Success: false, Message: "Configuration no longer exists.");
		}
		ConnectionLabStrategyItem strategy = BuildPhase1Strategies(node).FirstOrDefault((ConnectionLabStrategyItem x) => x.StrategyId == strategyId);
		if (strategy == null)
		{
			return (Success: false, Message: "Connection condition is not available for this configuration.");
		}
		Config config = AppManager.Instance.Config;
		AutoDirectSettingsState state = LoadAutoDirectSettingsState();
		Config candidateConfig = BuildConfigForStrategy(config, strategy);
		bool resetAutoDirectForZapret = false;
		if (BypassProfileManager.IsZapret2Profile(strategy.EffectiveBypassProfileId))
		{
			resetAutoDirectForZapret = ApplyZapretBaselineIfStillAutoOwned(candidateConfig, state);
		}
		bool wasRunning = CoreManager.Instance.IsRunning;
		ProfileItem profileItem = ((!wasRunning) ? null : (await ConfigHandler.GetDefaultServer(config)));
		ProfileItem previousNode = profileItem;
		string previousStrategy = ((previousNode == null || previousNode.ConfigType == EConfigType.SlipNet) ? "builtin:direct:v1" : BypassProfileManager.Instance.GetPreferredProfileId(previousNode.IndexId));
		CoreConfigContextBuilderAllResult context = await CoreConfigContextBuilder.BuildAll(candidateConfig, node);
		if (!context.Success)
		{
			return (Success: false, Message: "Configuration validation failed.");
		}
		await CoreManager.Instance.CoreStop();
		await CoreManager.Instance.LoadCore(context.MainResult.Context, context.PreSocksResult?.Context, GetEffectiveBypassId(strategy));
		if (!CoreManager.Instance.IsRunning)
		{
			await RestorePreviousAsync(wasRunning, previousNode, previousStrategy);
			return (Success: false, Message: "Could not connect: " + node.Remarks + " → " + strategy.StrategyName);
		}
		if (strategy.HasDirectSettings)
		{
			ApplyDirectSettings(config, strategy);
			BypassProfileManager.Instance.ClearPreferredProfileId(node.IndexId);
			if (await ConfigHandler.SaveConfig(config) != 0)
			{
				await CoreManager.Instance.CoreStop();
				await RestorePreviousAsync(wasRunning, previousNode, previousStrategy);
				return (Success: false, Message: "Connection started, but its Direct settings could not be saved.");
			}
			SaveAutoDirectSettingsState(new AutoDirectSettingsState(strategy.RouteOnly.Value, strategy.EnableIPv6Address.Value));
		}
		else if (node.ConfigType != EConfigType.SlipNet)
		{
			if (resetAutoDirectForZapret)
			{
				CopyDirectSettings(candidateConfig, config);
				if (await ConfigHandler.SaveConfig(config) != 0)
				{
					await CoreManager.Instance.CoreStop();
					await RestorePreviousAsync(wasRunning, previousNode, previousStrategy);
					return (Success: false, Message: "Zapret2 started, but Xray default settings could not be saved.");
				}
			}
			ClearAutoDirectSettingsState();
			BypassProfileManager.Instance.SetPreferredProfileId(node.IndexId, strategy.EffectiveBypassProfileId);
		}
		if (await ConfigHandler.SetDefaultServerIndex(config, node.IndexId) != 0)
		{
			return (Success: true, Message: $"Connected: {node.Remarks} → {strategy.StrategyName}. Selection could not be saved.");
		}
		return strategy.HasDirectSettings ? (Success: true, Message: $"Connected: {node.Remarks} → {strategy.StrategyName}. These v2rayN settings are now active.") : (Success: true, Message: "Connected: " + node.Remarks + " → " + strategy.StrategyName);
	}

	public async Task<(bool Success, string Message)> ConnectBestAsync()
	{
		ConnectionLabPairResult connectionLabPairResult = (from x in _results.Values
			where x.Status == BypassTestStatus.Pass
			orderby x.ElapsedMs, x.TestedAtUtc descending
			select x).FirstOrDefault();
		if ((object)connectionLabPairResult == null)
		{
			return (Success: false, Message: "No PASS result is available yet. Run Test all connections first.");
		}
		return await ConnectPairAsync(connectionLabPairResult.NodeId, connectionLabPairResult.StrategyId);
	}

	public async Task StopAsync()
	{
		await CoreManager.Instance.CoreStop();
	}

	private async Task<ConnectionLabRunResult> RunPairsAsync(IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> pairs, CancellationToken cancellationToken, IProgress<ConnectionLabProgressUpdate>? progress)
	{
		Config config = AppManager.Instance.Config;
		bool wasRunning = CoreManager.Instance.IsRunning;
		ProfileItem profileItem = ((!wasRunning) ? null : (await ConfigHandler.GetDefaultServer(config)));
		ProfileItem previousNode = profileItem;
		string previousStrategy = ((previousNode == null || previousNode.ConfigType == EConfigType.SlipNet) ? "builtin:direct:v1" : BypassProfileManager.Instance.GetPreferredProfileId(previousNode.IndexId));
		ConcurrentDictionary<string, ConnectionLabPairResult> runResults = new ConcurrentDictionary<string, ConnectionLabPairResult>(StringComparer.Ordinal);
		int completedCount = 0;
		bool cancelled = false;
		foreach (var pair2 in pairs)
		{
			progress?.Report(new ConnectionLabProgressUpdate(pair2.Node.IndexId, pair2.Strategy.StrategyId, ConnectionLabProgressState.Queued, 0, pairs.Count));
		}
		await CoreManager.Instance.CoreStop();
		bool flag;
		try
		{
			int num;
			_ = num - 2;
			_ = 2;
			try
			{
				List<List<(ProfileItem, ConnectionLabStrategyItem)>> list = (from @group in pairs.Where<(ProfileItem, ConnectionLabStrategyItem)>(((ProfileItem Node, ConnectionLabStrategyItem Strategy) tuple) => CanRunParallelIsolated(tuple.Node, tuple.Strategy)).GroupBy<(ProfileItem, ConnectionLabStrategyItem), string>(((ProfileItem Node, ConnectionLabStrategyItem Strategy) tuple) => tuple.Strategy.StrategyId, StringComparer.Ordinal)
					select @group.ToList()).ToList();
				List<List<(ProfileItem Node, ConnectionLabStrategyItem Strategy)>> zapretWaves = (from @group in pairs.Where<(ProfileItem, ConnectionLabStrategyItem)>(((ProfileItem Node, ConnectionLabStrategyItem Strategy) tuple) => CanRunParallelZapretWave(tuple.Node, tuple.Strategy)).GroupBy<(ProfileItem, ConnectionLabStrategyItem), string>(((ProfileItem Node, ConnectionLabStrategyItem Strategy) tuple) => GetZapretWaveKey(tuple.Node, tuple.Strategy), StringComparer.Ordinal)
					select @group.ToList()).ToList();
				List<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> exclusivePairs = pairs.Where<(ProfileItem, ConnectionLabStrategyItem)>(((ProfileItem Node, ConnectionLabStrategyItem Strategy) tuple) => !CanRunParallelIsolated(tuple.Node, tuple.Strategy) && !CanRunParallelZapretWave(tuple.Node, tuple.Strategy)).ToList();
				foreach (List<(ProfileItem, ConnectionLabStrategyItem)> item in list)
				{
					cancellationToken.ThrowIfCancellationRequested();
					await RunParallelWaveAsync(item, pairs.Count, runResults, () => Volatile.Read(in completedCount), () => Interlocked.Increment(ref completedCount), cancellationToken, progress);
				}
				foreach (List<(ProfileItem, ConnectionLabStrategyItem)> item2 in zapretWaves)
				{
					cancellationToken.ThrowIfCancellationRequested();
					await RunZapretWaveAsync(item2, pairs.Count, runResults, () => Volatile.Read(in completedCount), () => Interlocked.Increment(ref completedCount), cancellationToken, progress);
				}
				foreach (var pair in exclusivePairs)
				{
					cancellationToken.ThrowIfCancellationRequested();
					progress?.Report(new ConnectionLabProgressUpdate(pair.Node.IndexId, pair.Strategy.StrategyId, ConnectionLabProgressState.Testing, Volatile.Read(in completedCount), pairs.Count));
					ConnectionLabPairResult connectionLabPairResult = await RunPairCoreAsync(pair.Node, pair.Strategy, cancellationToken);
					_results[connectionLabPairResult.PairKey] = connectionLabPairResult;
					runResults[connectionLabPairResult.PairKey] = connectionLabPairResult;
					int completedCount2 = Interlocked.Increment(ref completedCount);
					progress?.Report(new ConnectionLabProgressUpdate(pair.Node.IndexId, pair.Strategy.StrategyId, ConnectionLabProgressState.Completed, completedCount2, pairs.Count, connectionLabPairResult));
				}
			}
			catch (OperationCanceledException)
			{
				cancelled = true;
			}
		}
		finally
		{
			await CoreManager.Instance.CoreStop();
			flag = await RestorePreviousAsync(wasRunning, previousNode, previousStrategy);
		}
		if (cancelled)
		{
			throw new OperationCanceledException(cancellationToken);
		}
		List<ConnectionLabPairResult> list2 = (from tuple in pairs
			select runResults.GetValueOrDefault(ConnectionLabPairResult.MakeKey(tuple.Node.IndexId, tuple.Strategy.StrategyId)) into result
			where (object)result != null
			select (result)).ToList();
		int value = list2.Count((ConnectionLabPairResult x) => x.Status == BypassTestStatus.Pass);
		string summary = $"Tested {list2.Count} connection combinations · {value} PASS." + (ParallelPairsUsed(pairs) ? " Direct and compatible Zapret2 tests ran concurrently by condition; incompatible/shared-state conditions were serialized." : string.Empty) + ((!wasRunning) ? string.Empty : (flag ? " Previous connection restored." : " Previous connection could not be restored."));
		return new ConnectionLabRunResult(list2, flag, summary);
	}

	private static bool ParallelPairsUsed(IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> pairs)
	{
		return pairs.Any<(ProfileItem, ConnectionLabStrategyItem)>(((ProfileItem Node, ConnectionLabStrategyItem Strategy) pair) => CanRunParallelIsolated(pair.Node, pair.Strategy) || CanRunParallelZapretWave(pair.Node, pair.Strategy));
	}

	internal static bool CanRunParallelIsolated(ProfileItem node, ConnectionLabStrategyItem strategy)
	{
		bool flag = !strategy.IsDirect || strategy.IsSlipNetNative;
		if (!flag)
		{
			EConfigType configType = node.ConfigType;
			bool flag2 = ((configType == EConfigType.Custom || configType == EConfigType.Outbound || configType == EConfigType.SlipNet) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return false;
		}
		ECoreType coreType = AppManager.Instance.GetCoreType(node, node.ConfigType);
		if (coreType == ECoreType.Xray || coreType == ECoreType.sing_box)
		{
			return true;
		}
		return false;
	}

	internal static bool CanRunParallelZapretWave(ProfileItem node, ConnectionLabStrategyItem strategy)
	{
		bool flag = !BypassProfileManager.IsZapret2Profile(strategy.EffectiveBypassProfileId) || strategy.IsSlipNetNative;
		if (!flag)
		{
			EConfigType configType = node.ConfigType;
			bool flag2 = ((configType == EConfigType.Custom || configType == EConfigType.Outbound || configType == EConfigType.SlipNet) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return false;
		}
		ECoreType coreType = AppManager.Instance.GetCoreType(node, node.ConfigType);
		if (coreType == ECoreType.Xray || coreType == ECoreType.sing_box)
		{
			return true;
		}
		return false;
	}

	private static string GetZapretWaveKey(ProfileItem node, ConnectionLabStrategyItem strategy)
	{
		string effectiveBypassProfileId = strategy.EffectiveBypassProfileId;
		int value = node.Port;
		if (Zapret2ProfileManager.Instance.TryGetProfile(effectiveBypassProfileId, out Zapret2ProfileDefinition profile) && profile.PortMode == "fixed")
		{
			value = profile.FixedPort;
		}
		return $"{effectiveBypassProfileId}|{value}";
	}

	private static async Task RunParallelWaveAsync(IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> wave, int totalCount, ConcurrentDictionary<string, ConnectionLabPairResult> runResults, Func<int> getCompleted, Func<int> incrementCompleted, CancellationToken cancellationToken, IProgress<ConnectionLabProgressUpdate>? progress)
	{
		IReadOnlyList<int> ports = AllocateParallelTestPorts(wave.Count);
		await Task.WhenAll(wave.Select<(ProfileItem, ConnectionLabStrategyItem), Task>(((ProfileItem Node, ConnectionLabStrategyItem Strategy) pair, int index) => RunParallelPairAsync(pair.Node, pair.Strategy, ports[index], totalCount, runResults, getCompleted, incrementCompleted, cancellationToken, progress)));
	}

	private static async Task RunZapretWaveAsync(IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> wave, int totalCount, ConcurrentDictionary<string, ConnectionLabPairResult> runResults, Func<int> getCompleted, Func<int> incrementCompleted, CancellationToken cancellationToken, IProgress<ConnectionLabProgressUpdate>? progress)
	{
		string effectiveBypassProfileId = wave[0].Strategy.EffectiveBypassProfileId;
		foreach (var item in wave)
		{
			progress?.Report(new ConnectionLabProgressUpdate(item.Node.IndexId, item.Strategy.StrategyId, ConnectionLabProgressState.Testing, getCompleted(), totalCount));
		}
		(bool, string) tuple = await Zapret2Manager.Instance.StartForNodesAsync(wave.Select<(ProfileItem, ConnectionLabStrategyItem), ProfileItem>(((ProfileItem Node, ConnectionLabStrategyItem Strategy) tuple3) => tuple3.Node).ToList(), effectiveBypassProfileId);
		if (!tuple.Item1)
		{
			if (tuple.Item2.Contains("could not resolve", StringComparison.OrdinalIgnoreCase) || tuple.Item2.Contains("same effective destination port", StringComparison.OrdinalIgnoreCase))
			{
				foreach (var pair in wave)
				{
					cancellationToken.ThrowIfCancellationRequested();
					ConnectionLabPairResult connectionLabPairResult = await RunPairCoreAsync(pair.Node, pair.Strategy, cancellationToken);
					Instance._results[connectionLabPairResult.PairKey] = connectionLabPairResult;
					runResults[connectionLabPairResult.PairKey] = connectionLabPairResult;
					int completedCount = incrementCompleted();
					progress?.Report(new ConnectionLabProgressUpdate(pair.Node.IndexId, pair.Strategy.StrategyId, ConnectionLabProgressState.Completed, completedCount, totalCount, connectionLabPairResult));
				}
				return;
			}
			{
				foreach (var item2 in wave)
				{
					ConnectionLabPairResult connectionLabPairResult2 = CreateResult(item2.Node, item2.Strategy, BypassTestStatus.Error, 1L, "Smart Test setup error: Zapret2 batch could not start: " + tuple.Item2);
					Instance._results[connectionLabPairResult2.PairKey] = connectionLabPairResult2;
					runResults[connectionLabPairResult2.PairKey] = connectionLabPairResult2;
					int completedCount2 = incrementCompleted();
					progress?.Report(new ConnectionLabProgressUpdate(item2.Node.IndexId, item2.Strategy.StrategyId, ConnectionLabProgressState.Completed, completedCount2, totalCount, connectionLabPairResult2));
				}
				return;
			}
		}
		try
		{
			await RunParallelWaveAsync(wave, totalCount, runResults, getCompleted, incrementCompleted, cancellationToken, progress);
		}
		finally
		{
			(bool, string) tuple2 = await Zapret2Manager.Instance.StopAsync();
			if (!tuple2.Item1)
			{
				Logging.SaveLog("Zapret2 batch cleanup warning: " + tuple2.Item2);
			}
		}
	}

	private static IReadOnlyList<int> AllocateParallelTestPorts(int count)
	{
		List<int> list = new List<int>(count);
		checked
		{
			int defaultPort = Math.Max(1024, AppManager.Instance.GetLocalPort(EInboundProtocol.speedtest) + 64);
			for (int i = 0; i < count; i++)
			{
				int freePort = Utils.GetFreePort(defaultPort);
				while (list.Contains(freePort))
				{
					freePort = Utils.GetFreePort(freePort + 1);
				}
				list.Add(freePort);
				defaultPort = freePort + 1;
			}
			return list;
		}
	}

	private static async Task RunParallelPairAsync(ProfileItem node, ConnectionLabStrategyItem strategy, int localPort, int totalCount, ConcurrentDictionary<string, ConnectionLabPairResult> runResults, Func<int> getCompleted, Func<int> incrementCompleted, CancellationToken cancellationToken, IProgress<ConnectionLabProgressUpdate>? progress)
	{
		progress?.Report(new ConnectionLabProgressUpdate(node.IndexId, strategy.StrategyId, ConnectionLabProgressState.Testing, getCompleted(), totalCount));
		ConnectionLabPairResult connectionLabPairResult = await RunParallelPairCoreAsync(node, strategy, localPort, cancellationToken);
		runResults[connectionLabPairResult.PairKey] = connectionLabPairResult;
		Instance._results[connectionLabPairResult.PairKey] = connectionLabPairResult;
		int completedCount = incrementCompleted();
		progress?.Report(new ConnectionLabProgressUpdate(node.IndexId, strategy.StrategyId, ConnectionLabProgressState.Completed, completedCount, totalCount, connectionLabPairResult));
	}

	private static async Task<ConnectionLabPairResult> RunParallelPairCoreAsync(ProfileItem node, ConnectionLabStrategyItem strategy, int localPort, CancellationToken cancellationToken)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		using CancellationTokenSource pairCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		pairCts.CancelAfter(PairTimeout);
		ProcessService processService = null;
		ConnectionLabPairResult result;
		try
		{
			_ = 2;
			try
			{
				Config testConfig = BuildConfigForStrategy(AppManager.Instance.Config, strategy);
				processService = await CoreManager.Instance.LoadCoreConfigIsolatedTest(testConfig, node, localPort);
				pairCts.Token.ThrowIfCancellationRequested();
				if ((processService == null || processService.HasExited) ? true : false)
				{
					result = CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds, "Smart Test harness error: isolated core did not reach running state.");
				}
				else if (!(await WaitForSocksPortAsync(localPort, pairCts.Token)))
				{
					result = CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds, "Smart Test harness error: isolated SOCKS port did not become ready.");
				}
				else
				{
					int num = await ProbeQuickPingAsync(testConfig, localPort, pairCts.Token);
					result = ((num > 0) ? CreateResult(node, strategy, BypassTestStatus.Pass, num, "Real ping succeeded through isolated local SOCKS.") : CreateResult(node, strategy, BypassTestStatus.Fail, stopwatch.ElapsedMilliseconds, "No real-ping response through isolated local SOCKS."));
				}
			}
			catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
			{
				result = CreateResult(node, strategy, BypassTestStatus.Timeout, stopwatch.ElapsedMilliseconds, "No ping response within 5 seconds.");
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex3)
			{
				Logging.SaveLog("Connection Lab parallel node=" + node.IndexId + " strategy=" + strategy.StrategyId, ex3);
				result = CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds, "Smart Test harness error (" + ex3.GetType().Name + ").");
			}
		}
		finally
		{
			if (processService != null)
			{
				await processService.StopAsync();
				processService.Dispose();
			}
		}
		return result;
	}

	private static async Task<bool> WaitForSocksPortAsync(int port, CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				using TcpClient tcp = new TcpClient();
				using CancellationTokenSource attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
				attemptCts.CancelAfter(TimeSpan.FromMilliseconds(100L));
				await tcp.ConnectAsync("127.0.0.1", port, attemptCts.Token);
				return true;
			}
			catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
			{
			}
			catch (SocketException)
			{
			}
			await Task.Delay(25, cancellationToken);
		}
		return false;
	}

	private static async Task<ConnectionLabPairResult> RunPairCoreAsync(ProfileItem node, ConnectionLabStrategyItem strategy, CancellationToken cancellationToken)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		using CancellationTokenSource pairCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		pairCts.CancelAfter(PairTimeout);
		ConnectionLabPairResult result;
		try
		{
			_ = 2;
			try
			{
				Config testConfig = BuildConfigForStrategy(AppManager.Instance.Config, strategy);
				CoreConfigContextBuilderAllResult coreConfigContextBuilderAllResult = await CoreConfigContextBuilder.BuildAll(testConfig, node);
				if (!coreConfigContextBuilderAllResult.Success)
				{
					result = CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds, "Smart Test setup error: configuration validation failed.");
				}
				else
				{
					await CoreManager.Instance.LoadCore(coreConfigContextBuilderAllResult.MainResult.Context, coreConfigContextBuilderAllResult.PreSocksResult?.Context, GetEffectiveBypassId(strategy));
					pairCts.Token.ThrowIfCancellationRequested();
					if (!CoreManager.Instance.IsRunning)
					{
						result = CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds, "Smart Test harness error: core did not reach running state.");
					}
					else
					{
						int num = await ProbeQuickPingAsync(testConfig, pairCts.Token);
						result = ((num > 0) ? CreateResult(node, strategy, BypassTestStatus.Pass, num, "Real ping succeeded through local SOCKS.") : CreateResult(node, strategy, BypassTestStatus.Fail, stopwatch.ElapsedMilliseconds, "No real-ping response through local SOCKS."));
					}
				}
			}
			catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
			{
				result = CreateResult(node, strategy, BypassTestStatus.Timeout, stopwatch.ElapsedMilliseconds, "No ping response within 5 seconds.");
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex3)
			{
				Logging.SaveLog("Connection Lab node=" + node.IndexId + " strategy=" + strategy.StrategyId, ex3);
				result = CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds, "Smart Test harness error (" + ex3.GetType().Name + ").");
			}
		}
		finally
		{
			await CoreManager.Instance.CoreStop();
		}
		return result;
	}

	internal static async Task<int> ProbeQuickPingAsync(Config config, CancellationToken cancellationToken)
	{
		int localPort = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
		return await ProbeQuickPingAsync(config, localPort, cancellationToken);
	}

	internal static async Task<int> ProbeQuickPingAsync(Config config, int port, CancellationToken cancellationToken)
	{
		return await ConnectionHandler.GetRealPingTime(new WebProxy($"socks5://{"127.0.0.1"}:{port}"), config.SpeedTestItem.SpeedPingTestUrl, cancellationToken);
	}

	private static async Task<bool> RestorePreviousAsync(bool wasRunning, ProfileItem? previousNode, string previousStrategy)
	{
		if (!wasRunning || previousNode == null)
		{
			return false;
		}
		try
		{
			CoreConfigContextBuilderAllResult coreConfigContextBuilderAllResult = await CoreConfigContextBuilder.BuildAll(AppManager.Instance.Config, previousNode);
			if (!coreConfigContextBuilderAllResult.Success)
			{
				return false;
			}
			await CoreManager.Instance.LoadCore(coreConfigContextBuilderAllResult.MainResult.Context, coreConfigContextBuilderAllResult.PreSocksResult?.Context, (previousNode.ConfigType == EConfigType.SlipNet) ? null : previousStrategy);
			return CoreManager.Instance.IsRunning;
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Connection Lab restore", ex);
			return false;
		}
	}

	private static ConnectionLabNodeItem BuildNode(ProfileItem node, IReadOnlyDictionary<string, ConnectionLabPairResult>? results)
	{
		bool flag = node.ConfigType == EConfigType.SlipNet;
		string displayTransport = GetDisplayTransport(node);
		IPAddress address;
		bool isDomainBased = !flag && !node.Address.IsNullOrEmpty() && !IPAddress.TryParse(node.Address, out address);
		IReadOnlyList<ConnectionLabStrategyItem> source = BuildPhase1Strategies(node);
		ConnectionLabPairResult passed = (from strategy in source
			select results?.GetValueOrDefault(strategy.PairKey) into result
			where (object)result != null && result.Status == BypassTestStatus.Pass
			orderby result.ElapsedMs
			select result).FirstOrDefault();
		List<ConnectionLabStrategyItem> strategies = source.Select(delegate(ConnectionLabStrategyItem strategy)
		{
			ConnectionLabPairResult connectionLabPairResult = results?.GetValueOrDefault(strategy.PairKey);
			return new ConnectionLabStrategyItem
			{
				NodeId = strategy.NodeId,
				StrategyId = strategy.StrategyId,
				StrategyName = strategy.StrategyName,
				EffectiveBypassProfileId = strategy.EffectiveBypassProfileId,
				IsDirect = strategy.IsDirect,
				IsSlipNetNative = strategy.IsSlipNetNative,
				RouteOnly = strategy.RouteOnly,
				EnableIPv6Address = strategy.EnableIPv6Address,
				Status = connectionLabPairResult?.Status,
				ElapsedMs = connectionLabPairResult?.ElapsedMs,
				Evidence = (connectionLabPairResult?.Evidence ?? "Not tested"),
				TestedAtUtc = connectionLabPairResult?.TestedAtUtc,
				IsBest = ((object)passed != null && connectionLabPairResult?.PairKey == passed.PairKey)
			};
		}).ToList();
		IPAddress address2;
		return new ConnectionLabNodeItem
		{
			NodeId = node.IndexId,
			Remarks = (node.Remarks.IsNullOrEmpty() ? "(unnamed)" : node.Remarks),
			Protocol = node.ConfigType.ToString(),
			Transport = (flag ? "native" : displayTransport),
			Security = (flag ? "SlipNet" : (node.StreamSecurity.IsNullOrEmpty() ? "none" : node.StreamSecurity)),
			AddressKind = (flag ? "opaque" : ((!IPAddress.TryParse(node.Address, out address2)) ? "Domain" : ((address2.AddressFamily == AddressFamily.InterNetworkV6) ? "IPv6" : "IPv4"))),
			IsDomainBased = isDomainBased,
			IsSlipNet = flag,
			CanResolveDomains = DomainCandidateResolverManager.Instance.CanResolve(node),
			CanScanSlipNet = flag,
			Strategies = strategies
		};
	}

	internal static string GetActiveStrategyId(ProfileItem node, Config config)
	{
		if (node.ConfigType == EConfigType.SlipNet)
		{
			return "builtin:slipnet:native:v1";
		}
		string preferredProfileId = BypassProfileManager.Instance.GetPreferredProfileId(node.IndexId);
		if (preferredProfileId != "builtin:direct:v1")
		{
			return preferredProfileId;
		}
		bool num = config.Inbound.FirstOrDefault()?.RouteOnly ?? false;
		bool enableIPv6Address = config.TunModeItem.EnableIPv6Address;
		if (!num)
		{
			if (!enableIPv6Address)
			{
				return "builtin:direct:ipv6off:normal:v1";
			}
			return "builtin:direct:ipv6on:normal:v1";
		}
		if (!enableIPv6Address)
		{
			return "builtin:direct:ipv6off:routeonly:v1";
		}
		return "builtin:direct:ipv6on:routeonly:v1";
	}

	internal static IReadOnlyList<ConnectionLabStrategyItem> BuildPhase1Strategies(ProfileItem node)
	{
		if (node.ConfigType == EConfigType.SlipNet)
		{
			return new global::_003C_003Ez__ReadOnlySingleElementList<ConnectionLabStrategyItem>(new ConnectionLabStrategyItem
			{
				NodeId = node.IndexId,
				StrategyId = "builtin:slipnet:native:v1",
				StrategyName = "SlipNet · Native",
				IsSlipNetNative = true
			});
		}
		List<ConnectionLabStrategyItem> list = new List<ConnectionLabStrategyItem>
		{
			BuildDirect(node, "builtin:direct:ipv6off:normal:v1", "Direct · IPv6 off · Normal", routeOnly: false, enableIPv6Address: false),
			BuildDirect(node, "builtin:direct:ipv6on:normal:v1", "Direct · IPv6 on · Normal", routeOnly: false, enableIPv6Address: true),
			BuildDirect(node, "builtin:direct:ipv6off:routeonly:v1", "Direct · IPv6 off · Route-only", routeOnly: true, enableIPv6Address: false),
			BuildDirect(node, "builtin:direct:ipv6on:routeonly:v1", "Direct · IPv6 on · Route-only", routeOnly: true, enableIPv6Address: true)
		};
		if (!BypassProfileManager.IsPhase1ZapretEligibleNode(node))
		{
			return list;
		}
		string[] array = new string[2] { "builtin:zapret2:tls-generic:v1", "builtin:zapret2:tls-ws:v1" };
		foreach (string profileId in array)
		{
			if (Zapret2ProfileManager.Instance.TryGetProfile(profileId, out Zapret2ProfileDefinition profile))
			{
				list.Add(new ConnectionLabStrategyItem
				{
					NodeId = node.IndexId,
					StrategyId = profile.Id,
					StrategyName = profile.Name,
					EffectiveBypassProfileId = profile.Id
				});
			}
		}
		return list;
	}

	private static ConnectionLabStrategyItem BuildDirect(ProfileItem node, string strategyId, string name, bool routeOnly, bool enableIPv6Address)
	{
		return new ConnectionLabStrategyItem
		{
			NodeId = node.IndexId,
			StrategyId = strategyId,
			StrategyName = name,
			EffectiveBypassProfileId = "builtin:direct:v1",
			IsDirect = true,
			RouteOnly = routeOnly,
			EnableIPv6Address = enableIPv6Address
		};
	}

	internal static Config BuildConfigForStrategy(Config source, ConnectionLabStrategyItem strategy)
	{
		Config? obj = JsonUtils.DeepCopy(source) ?? throw new InvalidOperationException("Could not clone v2rayN settings for Connection Lab.");
		ApplyDirectSettings(obj, strategy);
		return obj;
	}

	internal static void ApplyDirectSettings(Config config, ConnectionLabStrategyItem strategy)
	{
		if (strategy.HasDirectSettings)
		{
			config.TunModeItem.EnableIPv6Address = strategy.EnableIPv6Address.Value;
			if (config.Inbound.Count == 0)
			{
				throw new InvalidOperationException("v2rayN inbound settings are missing.");
			}
			config.Inbound[0].RouteOnly = strategy.RouteOnly.Value;
		}
	}

	internal static bool ApplyZapretBaselineIfStillAutoOwned(Config config, AutoDirectSettingsState? state)
	{
		if ((object)state == null || config.Inbound.Count == 0)
		{
			return false;
		}
		bool routeOnly = config.Inbound[0].RouteOnly;
		bool enableIPv6Address = config.TunModeItem.EnableIPv6Address;
		if (routeOnly != state.RouteOnly || enableIPv6Address != state.EnableIPv6Address)
		{
			return false;
		}
		config.Inbound[0].RouteOnly = false;
		config.TunModeItem.EnableIPv6Address = false;
		return true;
	}

	private static void CopyDirectSettings(Config source, Config target)
	{
		if (source.Inbound.Count == 0 || target.Inbound.Count == 0)
		{
			throw new InvalidOperationException("v2rayN inbound settings are missing.");
		}
		target.Inbound[0].RouteOnly = source.Inbound[0].RouteOnly;
		target.TunModeItem.EnableIPv6Address = source.TunModeItem.EnableIPv6Address;
	}

	private static AutoDirectSettingsState? LoadAutoDirectSettingsState()
	{
		string configPath = Utils.GetConfigPath("connection-lab-auto-direct-settings.json");
		if (!File.Exists(configPath))
		{
			return null;
		}
		try
		{
			return JsonSerializer.Deserialize<AutoDirectSettingsState>(File.ReadAllText(configPath));
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Connection Lab auto Direct state load", ex);
			return null;
		}
	}

	private static void SaveAutoDirectSettingsState(AutoDirectSettingsState state)
	{
		string configPath = Utils.GetConfigPath("connection-lab-auto-direct-settings.json");
		string contents = JsonSerializer.Serialize(state, new JsonSerializerOptions
		{
			WriteIndented = true
		});
		File.WriteAllText(configPath, contents);
	}

	private static void ClearAutoDirectSettingsState()
	{
		string configPath = Utils.GetConfigPath("connection-lab-auto-direct-settings.json");
		if (File.Exists(configPath))
		{
			File.Delete(configPath);
		}
	}

	private static string? GetEffectiveBypassId(ConnectionLabStrategyItem strategy)
	{
		if (strategy.IsSlipNetNative)
		{
			return null;
		}
		if (!strategy.EffectiveBypassProfileId.IsNullOrEmpty())
		{
			return strategy.EffectiveBypassProfileId;
		}
		return "builtin:direct:v1";
	}

	internal static string GetDisplayTransport(ProfileItem node)
	{
		string network = node.GetNetwork();
		if (!network.IsNullOrEmpty() && Enum.TryParse<ETransport>(network, ignoreCase: true, out var result))
		{
			return result.ToString();
		}
		if (!network.IsNullOrEmpty())
		{
			return network;
		}
		return "unknown";
	}

	private static ConnectionLabPairResult CreateResult(ProfileItem node, ConnectionLabStrategyItem strategy, BypassTestStatus status, long elapsedMs, string evidence)
	{
		return new ConnectionLabPairResult(node.IndexId, node.Remarks.IsNullOrEmpty() ? "(unnamed)" : node.Remarks, strategy.StrategyId, strategy.StrategyName, status, elapsedMs, evidence, DateTimeOffset.UtcNow);
	}
}
