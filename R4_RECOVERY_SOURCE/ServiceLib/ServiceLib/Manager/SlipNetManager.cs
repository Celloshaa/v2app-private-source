using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler.Fmt;
using ServiceLib.Models.CoreConfigs;
using ServiceLib.Models.Entities;
using ServiceLib.Services;

namespace ServiceLib.Manager;

public sealed class SlipNetManager
{
	public const string PinnedVersion = "v2.5.5";

	public const string BundledResolverSha256 = "6798aaf62ca0af5a17c51557c3f890adc8c6ea5c032f6f1a568178b683302064";

	private const int PreferredPort = 39110;

	private static readonly TimeSpan StartupReadinessTimeout = TimeSpan.FromSeconds(30L);

	private static readonly TimeSpan SocksProbeAttemptTimeout = TimeSpan.FromMilliseconds(500L);

	private static readonly Lazy<SlipNetManager> LazyInstance = new Lazy<SlipNetManager>(() => new SlipNetManager());

	private readonly SemaphoreSlim _lifecycleLock = new SemaphoreSlim(1, 1);

	private readonly object _scannerLock = new object();

	private readonly WindowsJobService? _ownerJob = CreateOwnerJob();

	private Process? _process;

	private Process? _scannerProcess;

	private Func<bool, string, Task>? _updateFunc;

	public static SlipNetManager Instance => LazyInstance.Value;

	public int LocalPort { get; private set; }

	public bool IsRunning
	{
		get
		{
			Process process = _process;
			if (process != null)
			{
				return !process.HasExited;
			}
			return false;
		}
	}

	private static WindowsJobService? CreateOwnerJob()
	{
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		return new WindowsJobService();
	}

	public async Task<SlipNetStartResult> StartAsync(ProfileItem node, Func<bool, string, Task>? updateFunc = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		await _lifecycleLock.WaitAsync(cancellationToken);
		try
		{
			await StopProcessOnlyAsync();
			if (node.ConfigType != EConfigType.SlipNet || !SlipNetFmt.IsSupportedUri(node.Address))
			{
				return new SlipNetStartResult(Success: false, "127.0.0.1", 0, "SlipNet profile is invalid.");
			}
			if (!Utils.IsWindows())
			{
				return new SlipNetStartResult(Success: false, "127.0.0.1", 0, "SlipNet Windows runtime is unavailable on this platform.");
			}
			string runtime = GetRuntimePath();
			if (!File.Exists(runtime))
			{
				return new SlipNetStartResult(Success: false, "127.0.0.1", 0, "SlipNet runtime is missing.");
			}
			ProtocolExtraItem protocolExtra = node.GetProtocolExtra();
			string listenHost = NormalizeListenHost(protocolExtra.SlipNetHost);
			string bridgeHost = ResolveBridgeHost(listenHost);
			_updateFunc = updateFunc;
			SlipNetManager slipNetManager = this;
			int? slipNetPort = protocolExtra.SlipNetPort;
			int localPort;
			if (slipNetPort.HasValue)
			{
				int valueOrDefault = slipNetPort.GetValueOrDefault();
				if (valueOrDefault > 0 && valueOrDefault < 65536)
				{
					localPort = protocolExtra.SlipNetPort.Value;
					goto IL_0200;
				}
			}
			localPort = Utils.GetFreePort(39110);
			goto IL_0200;
			IL_0200:
			slipNetManager.LocalPort = localPort;
			await EmitStageAsync("starting_slipnet");
			Process process = CreateProcess(CreateConnectStartInfo(runtime, node, listenHost, LocalPort), node.Address, updateFunc);
			try
			{
				if (!process.Start())
				{
					process.Dispose();
					return new SlipNetStartResult(Success: false, bridgeHost, 0, "SlipNet process did not start.");
				}
				if (_ownerJob != null && !_ownerJob.AddProcess(process.Handle))
				{
					process.Kill(entireProcessTree: true);
					process.Dispose();
					return new SlipNetStartResult(Success: false, bridgeHost, 0, "SlipNet process could not be attached to the app lifetime.");
				}
				process.BeginOutputReadLine();
				process.BeginErrorReadLine();
				_process = process;
			}
			catch (Exception ex)
			{
				process.Dispose();
				return new SlipNetStartResult(Success: false, bridgeHost, 0, "SlipNet process start failed (" + ex.GetType().Name + ").");
			}
			await EmitStageAsync("waiting_slipnet_socks");
			if (!(await WaitForSocksReadyAsync(bridgeHost, LocalPort, StartupReadinessTimeout, delegate
			{
				Process process2 = _process;
				return process2 != null && !process2.HasExited;
			}, cancellationToken)))
			{
				await StopProcessOnlyAsync();
				return new SlipNetStartResult(Success: false, bridgeHost, 0, "SlipNet local SOCKS endpoint did not become ready.");
			}
			await EmitStageAsync("slipnet_ready");
			return new SlipNetStartResult(Success: true, bridgeHost, LocalPort, "SlipNet local SOCKS endpoint is ready.");
		}
		finally
		{
			_lifecycleLock.Release();
		}
	}

	public async Task StopAsync()
	{
		await _lifecycleLock.WaitAsync();
		try
		{
			if (_process != null)
			{
				await EmitStageAsync("stopping_slipnet");
			}
			await StopProcessOnlyAsync();
			LocalPort = 0;
			await EmitStageAsync("inactive");
			_updateFunc = null;
		}
		finally
		{
			_lifecycleLock.Release();
		}
	}

	public async Task<SlipNetScanResult> ScanAsync(ProfileItem node, SlipNetScanOptions options, Func<string, Task>? onOutput = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (node.ConfigType != EConfigType.SlipNet)
		{
			return new SlipNetScanResult(Success: false, -1, string.Empty, "SlipNet profile is invalid.");
		}
		if (options.UseConfig && !SlipNetFmt.IsSupportedUri(node.Address))
		{
			return new SlipNetScanResult(Success: false, -1, string.Empty, "SlipNet profile is invalid.");
		}
		if (!options.UseConfig && options.Domain.IsNullOrEmpty())
		{
			return new SlipNetScanResult(Success: false, -1, string.Empty, "A scan domain is required when the profile config is not used.");
		}
		if (!Utils.IsWindows())
		{
			return new SlipNetScanResult(Success: false, -1, string.Empty, "SlipNet scanner is unavailable on this platform.");
		}
		string runtime = GetRuntimePath();
		if (!File.Exists(runtime))
		{
			return new SlipNetScanResult(Success: false, -1, string.Empty, "SlipNet runtime is missing.");
		}
		string tempRoot = Path.Combine(Path.GetTempPath(), $"v2app-slipnet-scan-{Guid.NewGuid():N}");
		Directory.CreateDirectory(tempRoot);
		StringBuilder buffer = new StringBuilder();
		Process scanner = null;
		try
		{
			string outputPath = options.OutputPath.TrimEx().NullIfEmpty() ?? Path.Combine(tempRoot, "results.txt");
			string resolverPath = null;
			if (options.ResolverIp.IsNullOrEmpty())
			{
				if (options.ResolverFile.IsNotEmpty())
				{
					resolverPath = options.ResolverFile.TrimEx();
					if (!File.Exists(resolverPath))
					{
						return new SlipNetScanResult(Success: false, -1, string.Empty, "The custom resolver file does not exist.");
					}
				}
				else if (options.ResolverIps.IsNotEmpty())
				{
					IReadOnlyList<string> readOnlyList = ParseResolverIps(options.ResolverIps);
					if (readOnlyList.Count == 0)
					{
						return new SlipNetScanResult(Success: false, -1, string.Empty, "The custom resolver list contains no valid IP addresses.");
					}
					resolverPath = Path.Combine(tempRoot, "custom-resolvers.txt");
					await File.WriteAllLinesAsync(resolverPath, readOnlyList, cancellationToken);
				}
				else
				{
					resolverPath = GetBundledResolversPath(runtime);
					if (!File.Exists(resolverPath))
					{
						return new SlipNetScanResult(Success: false, -1, string.Empty, "The bundled SlipNet resolver repository is missing.");
					}
				}
			}
			ProcessStartInfo startInfo = CreateScanStartInfo(runtime, node, options, resolverPath, outputPath);
			scanner = new Process
			{
				StartInfo = startInfo,
				EnableRaisingEvents = true
			};
			DataReceivedEventHandler value = delegate(object _, DataReceivedEventArgs eventArgs)
			{
				if (!eventArgs.Data.IsNullOrEmpty())
				{
					string text = SanitizeOutput(eventArgs.Data, node.Address);
					lock (buffer)
					{
						buffer.AppendLine(text);
					}
					if (onOutput != null)
					{
						_ = onOutput(text);
					}
				}
			};
			scanner.OutputDataReceived += value;
			scanner.ErrorDataReceived += value;
			lock (_scannerLock)
			{
				Process scannerProcess = _scannerProcess;
				if (scannerProcess != null && !scannerProcess.HasExited)
				{
					scanner.Dispose();
					return new SlipNetScanResult(Success: false, -1, string.Empty, "SlipNet scanner is already running.");
				}
				_scannerProcess = scanner;
			}
			if (!scanner.Start())
			{
				return new SlipNetScanResult(Success: false, -1, string.Empty, "SlipNet scanner did not start.");
			}
			if (_ownerJob != null && !_ownerJob.AddProcess(scanner.Handle))
			{
				scanner.Kill(entireProcessTree: true);
				return new SlipNetScanResult(Success: false, -1, string.Empty, "SlipNet scanner could not be attached to the app lifetime.");
			}
			scanner.BeginOutputReadLine();
			scanner.BeginErrorReadLine();
			await scanner.WaitForExitAsync(cancellationToken);
			int exitCode = scanner.ExitCode;
			if (File.Exists(outputPath))
			{
				string value2 = SanitizeOutput(await File.ReadAllTextAsync(outputPath, cancellationToken), node.Address);
				if (value2.IsNotEmpty())
				{
					lock (buffer)
					{
						if (buffer.Length > 0)
						{
							buffer.AppendLine();
						}
						buffer.Append(value2);
					}
				}
			}
			string output = buffer.ToString();
			return new SlipNetScanResult(exitCode == 0, exitCode, output, (exitCode == 0) ? "SlipNet scan completed." : "SlipNet scan failed.");
		}
		catch (OperationCanceledException)
		{
			await StopScannerProcessAsync(scanner);
			return new SlipNetScanResult(Success: false, -1, buffer.ToString(), "SlipNet scan cancelled.");
		}
		catch (Exception ex2)
		{
			await StopScannerProcessAsync(scanner);
			return new SlipNetScanResult(Success: false, -1, buffer.ToString(), "SlipNet scanner failed (" + ex2.GetType().Name + ").");
		}
		finally
		{
			lock (_scannerLock)
			{
				if (_scannerProcess == scanner)
				{
					_scannerProcess = null;
				}
			}
			scanner?.Dispose();
			try
			{
				Directory.Delete(tempRoot, recursive: true);
			}
			catch
			{
			}
		}
	}

	public async Task CancelScanAsync()
	{
		Process scannerProcess;
		lock (_scannerLock)
		{
			scannerProcess = _scannerProcess;
		}
		await StopScannerProcessAsync(scannerProcess);
	}

	internal static ProfileItem CreateBridgeProfile(ProfileItem source, int localPort)
	{
		return CreateBridgeProfile(source, "127.0.0.1", localPort);
	}

	internal static ProfileItem CreateBridgeProfile(ProfileItem source, string bridgeHost, int localPort)
	{
		return new ProfileItem
		{
			IndexId = source.IndexId,
			Subid = source.Subid,
			IsSub = source.IsSub,
			Remarks = source.Remarks,
			CoreType = ECoreType.Xray,
			ConfigType = EConfigType.SOCKS,
			Address = bridgeHost,
			Port = localPort,
			Network = string.Empty,
			StreamSecurity = string.Empty
		};
	}

	internal static CoreConfigContext CreateBridgeContext(CoreConfigContext source, int localPort)
	{
		return CreateBridgeContext(source, "127.0.0.1", localPort);
	}

	internal static CoreConfigContext CreateBridgeContext(CoreConfigContext source, string bridgeHost, int localPort)
	{
		ProfileItem profileItem = CreateBridgeProfile(source.Node, bridgeHost, localPort);
		Dictionary<string, ProfileItem> dictionary = new Dictionary<string, ProfileItem>(source.AllProxiesMap, StringComparer.Ordinal);
		foreach (string item in (from pair in dictionary
			where pair.Value.IndexId == source.Node.IndexId
			select pair.Key).ToList())
		{
			dictionary[item] = profileItem;
		}
		dictionary[profileItem.IndexId] = profileItem;
		if (profileItem.Remarks.IsNotEmpty())
		{
			dictionary["remark:" + profileItem.Remarks] = profileItem;
		}
		return source with
		{
			Node = profileItem,
			RunCoreType = ECoreType.Xray,
			AllProxiesMap = dictionary
		};
	}

	internal static ProcessStartInfo CreateConnectStartInfo(string runtime, ProfileItem node, int localPort)
	{
		return CreateConnectStartInfo(runtime, node, "127.0.0.1", localPort);
	}

	internal static ProcessStartInfo CreateConnectStartInfo(string runtime, ProfileItem node, string listenHost, int localPort)
	{
		ProcessStartInfo processStartInfo = CreateBaseStartInfo(runtime);
		foreach (string item in BuildConnectArguments(node, listenHost, localPort))
		{
			processStartInfo.ArgumentList.Add(item);
		}
		return processStartInfo;
	}

	internal static IReadOnlyList<string> BuildConnectArguments(ProfileItem node, string listenHost, int localPort)
	{
		List<string> list = new List<string>
		{
			"--host",
			NormalizeListenHost(listenHost),
			"--port",
			localPort.ToString()
		};
		ProtocolExtraItem protocolExtra = node.GetProtocolExtra();
		AddOption(list, "--dns", protocolExtra.SlipNetDns);
		if (protocolExtra.SlipNetDirect == true)
		{
			list.Add("--direct");
		}
		AddOption(list, "--utls", protocolExtra.SlipNetUtls);
		AddOption(list, "--max-query-size", protocolExtra.SlipNetMaxQuerySize);
		AddOption(list, "--max-qname-len", protocolExtra.SlipNetMaxQnameLen);
		AddOption(list, "--resolver-mode", protocolExtra.SlipNetResolverMode);
		AddOption(list, "--spread-count", protocolExtra.SlipNetSpreadCount);
		AddOption(list, "--vaydns-record-type", protocolExtra.SlipNetVayRecordType);
		AddOptionAllowZero(list, "--vaydns-rps", protocolExtra.SlipNetVayRps);
		if (protocolExtra.SlipNetVayDnsttCompat == true)
		{
			list.Add("--vaydns-dnstt-compat");
		}
		AddOption(list, "--vaydns-idle-timeout", protocolExtra.SlipNetVayIdleTimeout);
		AddOption(list, "--vaydns-keepalive", protocolExtra.SlipNetVayKeepalive);
		AddOption(list, "--vaydns-udp-timeout", protocolExtra.SlipNetVayUdpTimeout);
		AddOptionAllowZero(list, "--vaydns-max-labels", protocolExtra.SlipNetVayMaxLabels);
		AddOption(list, "--vaydns-client-id-size", protocolExtra.SlipNetVayClientIdSize);
		list.Add(node.Address);
		return list;
	}

	internal static ProcessStartInfo CreateScanStartInfo(string runtime, ProfileItem node, SlipNetScanOptions options, string? resolverPath, string outputPath)
	{
		ProcessStartInfo processStartInfo = CreateBaseStartInfo(runtime);
		foreach (string item in BuildScanArguments(node, options, resolverPath, outputPath))
		{
			processStartInfo.ArgumentList.Add(item);
		}
		return processStartInfo;
	}

	internal static IReadOnlyList<string> BuildScanArguments(ProfileItem node, SlipNetScanOptions options, string? resolverPath, string outputPath)
	{
		List<string> list = new List<string> { "scan" };
		if (options.UseConfig)
		{
			list.Add("--config");
			list.Add(node.Address);
		}
		else
		{
			list.Add("--domain");
			list.Add(options.Domain.TrimEx());
		}
		if (options.ResolverIp.IsNotEmpty())
		{
			list.Add("--ip");
			list.Add(options.ResolverIp.TrimEx());
		}
		else
		{
			if (resolverPath.IsNullOrEmpty())
			{
				throw new InvalidOperationException("A resolver file is required when --ip is not used.");
			}
			list.Add("--ips");
			list.Add(resolverPath);
		}
		AddOption(list, "--timeout", options.TimeoutMs);
		AddOption(list, "--concurrency", options.Concurrency);
		AddOption(list, "--port", options.DnsPort);
		if (options.E2E)
		{
			list.Add("--e2e");
		}
		if (options.E2EOnly)
		{
			list.Add("--e2e-only");
		}
		AddOption(list, "--pubkey", options.PublicKey);
		if (options.NoizDns)
		{
			list.Add("--noizdns");
		}
		if (options.VayDns)
		{
			list.Add("--vaydns");
		}
		AddOption(list, "--e2e-concurrency", options.E2EConcurrency);
		AddOption(list, "--e2e-timeout", options.E2ETimeoutMs);
		AddOption(list, "--e2e-url", options.E2EUrl);
		AddOptionAllowZero(list, "--e2e-threshold", options.E2EThreshold);
		if (options.Verify)
		{
			list.Add("--verify");
		}
		AddOption(list, "--prism-timeout", options.PrismTimeoutMs);
		AddOption(list, "--probes", options.Probes);
		AddOption(list, "--threshold", options.Threshold);
		AddOptionAllowZero(list, "--response-size", options.ResponseSize);
		if (options.Prefilter)
		{
			list.Add("--prefilter");
		}
		AddOption(list, "--max-query-size", options.MaxQuerySize);
		list.Add("--output");
		list.Add(outputPath);
		return list;
	}

	internal static string BuildConnectCommandPreview(ProfileItem node)
	{
		ProtocolExtraItem protocolExtra = node.GetProtocolExtra();
		string listenHost = NormalizeListenHost(protocolExtra.SlipNetHost);
		int? slipNetPort = protocolExtra.SlipNetPort;
		int num;
		int num2;
		if (slipNetPort.HasValue)
		{
			int valueOrDefault = slipNetPort.GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				num = ((valueOrDefault < 65536) ? 1 : 0);
				if (num == 0)
				{
					goto IL_0041;
				}
				num2 = protocolExtra.SlipNetPort.Value;
				goto IL_0057;
			}
		}
		num = 0;
		goto IL_0041;
		IL_0057:
		int localPort = num2;
		List<string> list = BuildConnectArguments(node, listenHost, localPort).ToList();
		checked
		{
			if (num == 0)
			{
				int num3 = list.IndexOf("--port");
				if (num3 >= 0 && num3 + 1 < list.Count)
				{
					list[num3 + 1] = "<auto-free-port>";
				}
			}
			return FormatCommandPreview(list, node.Address);
		}
		IL_0041:
		num2 = 39110;
		goto IL_0057;
	}

	internal static string BuildScanCommandPreview(ProfileItem node, SlipNetScanOptions options)
	{
		string resolverPath = (options.ResolverIp.IsNotEmpty() ? null : (options.ResolverFile.IsNotEmpty() ? options.ResolverFile.TrimEx() : ((!options.ResolverIps.IsNotEmpty()) ? "<bundled-resolvers.txt>" : "<temporary-resolver-list>")));
		string outputPath = options.OutputPath.TrimEx().NullIfEmpty() ?? "<temporary-results-file>";
		return FormatCommandPreview(BuildScanArguments(node, options, resolverPath, outputPath), node.Address);
	}

	internal static string GetBundledResolversPath(string runtime)
	{
		return Path.Combine(Path.GetDirectoryName(runtime) ?? Utils.StartupPath(), "resolvers.txt");
	}

	internal static IReadOnlyList<string> ParseResolverIps(string? value)
	{
		if (value.IsNullOrEmpty())
		{
			return Array.Empty<string>();
		}
		IPAddress address;
		return (from candidate in value.Split(new char[6] { '\r', '\n', ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			where IPAddress.TryParse(candidate, out address)
			select candidate).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToList();
	}

	internal static string NormalizeListenHost(string? host)
	{
		return host.TrimEx().NullIfEmpty() ?? "127.0.0.1";
	}

	internal static string ResolveBridgeHost(string listenHost)
	{
		string text = NormalizeListenHost(listenHost);
		if (!text.Equals("0.0.0.0", StringComparison.OrdinalIgnoreCase) && !text.Equals("::", StringComparison.OrdinalIgnoreCase) && !text.Equals("[::]", StringComparison.OrdinalIgnoreCase) && !text.Equals("localhost", StringComparison.OrdinalIgnoreCase))
		{
			return text;
		}
		return "127.0.0.1";
	}

	private static string FormatCommandPreview(IEnumerable<string> args, string canonicalUri)
	{
		return SanitizeOutput("slipnet " + string.Join(" ", args.Select(QuoteArgument)), canonicalUri);
	}

	private static string QuoteArgument(string value)
	{
		if (value.Length == 0)
		{
			return "\"\"";
		}
		if (!value.Any(char.IsWhiteSpace) && !value.Contains('"'))
		{
			return value;
		}
		return "\"" + value.Replace("\"", "\\\"") + "\"";
	}

	internal static string SanitizeOutput(string? value, string? canonicalUri = null)
	{
		if (value.IsNullOrEmpty())
		{
			return string.Empty;
		}
		string text = value;
		if (canonicalUri.IsNotEmpty())
		{
			text = text.Replace(canonicalUri, "[slipnet-config-redacted]", StringComparison.Ordinal);
		}
		text = Regex.Replace(text, "slipnet(?:-enc)?://[^\\s\\r\\n]+", "[slipnet-config-redacted]", RegexOptions.IgnoreCase);
		text = Regex.Replace(text, "(?i)(password|passwd|token|secret|private[_-]?key|ssh[_-]?key)\\s*[:=]\\s*[^\\s,;]+", "$1=[redacted]");
		return Regex.Replace(text, "://[^\\s/@:]+:[^\\s/@]+@", "://[credentials-redacted]@");
	}

	internal static Task<bool> WaitForSocksReadyAsync(int port, TimeSpan timeout, Func<bool>? processAlive = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		return WaitForSocksReadyAsync("127.0.0.1", port, timeout, processAlive, cancellationToken);
	}

	internal static async Task<bool> WaitForSocksReadyAsync(string host, int port, TimeSpan timeout, Func<bool>? processAlive = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource timeoutCts = new CancellationTokenSource(timeout);
		using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(timeoutCts.Token, cancellationToken);
		CancellationToken token = linkedCts.Token;
		ReadOnlyMemory<byte> greeting = new byte[3] { 5, 1, 0 };
		while (!token.IsCancellationRequested)
		{
			if (processAlive != null && !processAlive())
			{
				return false;
			}
			using TcpClient tcp = new TcpClient();
			using CancellationTokenSource attemptCts = new CancellationTokenSource(SocksProbeAttemptTimeout);
			using CancellationTokenSource attemptLinked = CancellationTokenSource.CreateLinkedTokenSource(token, attemptCts.Token);
			try
			{
				await tcp.ConnectAsync(host, port, attemptLinked.Token);
				NetworkStream stream = tcp.GetStream();
				await stream.WriteAsync(greeting, attemptLinked.Token);
				byte[] response = new byte[2];
				if (await stream.ReadAsync(response, attemptLinked.Token) == 2 && response[0] == 5 && response[1] != byte.MaxValue)
				{
					return true;
				}
			}
			catch (OperationCanceledException) when (!token.IsCancellationRequested)
			{
			}
			catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
			{
				return false;
			}
			catch (SocketException)
			{
			}
			try
			{
				await Task.Delay(50, token);
			}
			catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
			{
				break;
			}
		}
		return false;
	}

	private static ProcessStartInfo CreateBaseStartInfo(string runtime)
	{
		return new ProcessStartInfo
		{
			FileName = runtime,
			WorkingDirectory = (Path.GetDirectoryName(runtime) ?? Utils.StartupPath()),
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};
	}

	private static Process CreateProcess(ProcessStartInfo startInfo, string canonicalUri, Func<bool, string, Task>? updateFunc)
	{
		Process process = new Process();
		process.StartInfo = startInfo;
		process.EnableRaisingEvents = true;
		DataReceivedEventHandler value = delegate(object _, DataReceivedEventArgs eventArgs)
		{
			if (!eventArgs.Data.IsNullOrEmpty() && updateFunc != null)
			{
				_ = updateFunc(arg1: false, SanitizeOutput(eventArgs.Data, canonicalUri) + Environment.NewLine);
			}
		};
		process.OutputDataReceived += value;
		process.ErrorDataReceived += value;
		return process;
	}

	private static void AddOption(List<string> args, string name, string? value)
	{
		if (!value.IsNullOrEmpty())
		{
			args.Add(name);
			args.Add(value.TrimEx());
		}
	}

	private static void AddOption(List<string> args, string name, int? value)
	{
		if (value.HasValue && value.GetValueOrDefault() > 0)
		{
			args.Add(name);
			args.Add(value.Value.ToString());
		}
	}

	private static void AddOptionAllowZero(List<string> args, string name, int? value)
	{
		if ((value.HasValue && value.GetValueOrDefault() >= 0) || 1 == 0)
		{
			args.Add(name);
			args.Add(value.Value.ToString());
		}
	}

	private static string GetRuntimePath()
	{
		return Utils.GetBinPath("slipnet.exe", "slipnet");
	}

	private async Task EmitStageAsync(string stage)
	{
		if (_updateFunc != null)
		{
			await _updateFunc(arg1: false, "SlipNet stage=" + stage + Environment.NewLine);
		}
	}

	private async Task StopProcessOnlyAsync()
	{
		Process process = _process;
		_process = null;
		if (process == null)
		{
			return;
		}
		try
		{
			if (!process.HasExited)
			{
				process.Kill(entireProcessTree: true);
				await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(2L));
			}
		}
		catch
		{
		}
		finally
		{
			process.Dispose();
		}
	}

	private static async Task StopScannerProcessAsync(Process? scanner)
	{
		if (scanner == null)
		{
			return;
		}
		try
		{
			if (!scanner.HasExited)
			{
				scanner.Kill(entireProcessTree: true);
				await scanner.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(2L));
			}
		}
		catch
		{
		}
	}
}
