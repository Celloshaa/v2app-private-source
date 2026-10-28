using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Handler.Builder;
using ServiceLib.Models.Configs;
using ServiceLib.Models.CoreConfigs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;
using ServiceLib.Services;

namespace ServiceLib.Manager;

public class CoreManager
{
	private static readonly Lazy<CoreManager> _instance = new Lazy<CoreManager>(() => new CoreManager());

	private Config _config;

	[SupportedOSPlatform("windows")]
	private WindowsJobService? _processJob;

	private readonly object _processJobLock = new object();

	private static readonly SemaphoreSlim _isolatedConfigBuildGate = new SemaphoreSlim(1, 1);

	private ProcessService? _processService;

	private ProcessService? _processPreService;

	private bool _linuxSudo;

	private Func<bool, string, Task>? _updateFunc;

	private const string _tag = "CoreHandler";

	public static CoreManager Instance => _instance.Value;

	public bool IsRunning
	{
		get
		{
			ProcessService processService = _processService;
			if (processService != null)
			{
				return !processService.HasExited;
			}
			return false;
		}
	}

	public async Task Init(Config config, Func<bool, string, Task> updateFunc)
	{
		_config = config;
		_updateFunc = updateFunc;
		if (Environment.GetEnvironmentVariable("V2RAYN_LOCAL_APPLICATION_DATA_V2") == "1")
		{
			string baseDirectory = Utils.GetBaseDirectory("bin");
			string binPath = Utils.GetBinPath("");
			if (baseDirectory != binPath)
			{
				FileUtils.CopyDirectory(baseDirectory, binPath, recursive: true, overwrite: false);
			}
		}
		if (!Utils.IsNonWindows())
		{
			return;
		}
		List<CoreInfo> coreInfo = CoreInfoManager.Instance.GetCoreInfo();
		foreach (CoreInfo it in coreInfo)
		{
			if (it.CoreType == ECoreType.v2rayN)
			{
				if (Utils.UpgradeAppExists(out string upgradeFileName))
				{
					await Utils.SetLinuxChmod(upgradeFileName);
				}
				continue;
			}
			foreach (string coreEx in it.CoreExes)
			{
				string binPath2 = Utils.GetBinPath(Utils.GetExeName(coreEx), it.CoreType.ToString());
				if (File.Exists(binPath2))
				{
					await Utils.SetLinuxChmod(binPath2);
				}
			}
		}
	}

	public async Task LoadCore(CoreConfigContext? mainContext, CoreConfigContext? preContext, string? bypassProfileIdOverride = null)
	{
		if (mainContext == null)
		{
			await UpdateFunc(notify: false, ResUI.CheckServerSettings);
			return;
		}
		ProfileItem node = mainContext.Node;
		bool isSlipNet = node.ConfigType == EConfigType.SlipNet;
		CoreConfigContext runContext = mainContext;
		string fileName = Utils.GetBinConfigPath("config.json");
		if (!isSlipNet)
		{
			RetResult retResult = await CoreConfigHandler.GenerateClientConfig(runContext, fileName);
			if (!retResult.Success)
			{
				await UpdateFunc(notify: true, retResult.Msg);
				return;
			}
		}
		await UpdateFunc(notify: false, node.GetSummary() ?? "");
		await UpdateFunc(notify: false, Utils.GetRuntimeInfo() ?? "");
		await UpdateFunc(notify: false, string.Format(ResUI.StartService, DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")));
		await CoreStop();
		await Task.Delay(100);
		if (Utils.IsWindows() && ((mainContext?.IsTunEnabled ?? false) || (preContext?.IsTunEnabled ?? false)))
		{
			await Task.Delay(100);
			await WindowsUtils.RemoveTunDevice();
			LifecycleGuardManager.Instance.MarkTunOwned(owned: true);
		}
		if (isSlipNet)
		{
			SlipNetStartResult slipNetStart = await SlipNetManager.Instance.StartAsync(node, UpdateFunc);
			await UpdateFunc(notify: false, slipNetStart.Message);
			if (!slipNetStart.Success)
			{
				await UpdateFunc(notify: true, slipNetStart.Message);
				return;
			}
			runContext = SlipNetManager.CreateBridgeContext(mainContext, slipNetStart.BridgeHost, slipNetStart.LocalPort);
			RetResult bridgeConfig = await CoreConfigHandler.GenerateClientConfig(runContext, fileName);
			if (!bridgeConfig.Success)
			{
				await SlipNetManager.Instance.StopAsync();
				await UpdateFunc(notify: true, bridgeConfig.Msg);
				return;
			}
			await UpdateFunc(notify: false, "SlipNet stage=starting_xray" + Environment.NewLine);
		}
		else
		{
			(bool Success, string Message) bypassResult = await Zapret2Manager.Instance.StartForNodeAsync(node, bypassProfileIdOverride);
			await UpdateFunc(notify: false, bypassResult.Message);
			if (!bypassResult.Success)
			{
				await UpdateFunc(notify: true, bypassResult.Message);
				return;
			}
		}
		await CoreStart(runContext);
		if (_processService == null)
		{
			if (isSlipNet)
			{
				await SlipNetManager.Instance.StopAsync();
			}
			else
			{
				await Zapret2Manager.Instance.StopAsync();
			}
			return;
		}
		if (isSlipNet)
		{
			await UpdateFunc(notify: false, "SlipNet stage=active" + Environment.NewLine);
		}
		await WaitForProxyPort(preContext);
		await CoreStartPreService(preContext);
		AppManager.Instance.RunningCoreType = preContext?.RunCoreType ?? runContext.RunCoreType;
		if (_processService != null)
		{
			await UpdateFunc(notify: true, node.GetSummary() ?? "");
		}
	}

	public async Task<ProcessService?> LoadCoreConfigSpeedtest(List<ServerTestItem> selecteds)
	{
		ServerTestItem? serverTestItem = selecteds.FirstOrDefault();
		ECoreType coreType = ((serverTestItem != null && serverTestItem.CoreType == ECoreType.sing_box) ? ECoreType.sing_box : ECoreType.Xray);
		string fileName = $"configTest{Utils.GetGuid(full: false)}.json";
		string configPath = Utils.GetBinConfigPath(fileName);
		RetResult result = await CoreConfigHandler.GenerateClientSpeedtestConfig(_config, configPath, selecteds, coreType);
		await UpdateFunc(notify: false, result.Msg);
		if (!result.Success)
		{
			return null;
		}
		await UpdateFunc(notify: false, string.Format(ResUI.StartService, DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")));
		await UpdateFunc(notify: false, configPath);
		CoreInfo coreInfo = CoreInfoManager.Instance.GetCoreInfo(coreType);
		return await RunProcess(coreInfo, fileName, displayLog: true, mayNeedSudo: false);
	}

	public async Task<ProcessService?> LoadCoreConfigSpeedtest(ServerTestItem testItem)
	{
		ProfileItem profileItem = await AppManager.Instance.GetProfileItem(testItem.IndexId);
		if (profileItem == null)
		{
			return null;
		}
		string fileName = $"configTest{Utils.GetGuid(full: false)}.json";
		string configPath = Utils.GetBinConfigPath(fileName);
		var (context, _) = await CoreConfigContextBuilder.Build(_config, profileItem);
		if (!(await CoreConfigHandler.GenerateClientSpeedtestConfig(_config, context, testItem, configPath)).Success)
		{
			return null;
		}
		ECoreType runCoreType = context.RunCoreType;
		CoreInfo coreInfo = CoreInfoManager.Instance.GetCoreInfo(runCoreType);
		return await RunProcess(coreInfo, fileName, displayLog: true, mayNeedSudo: false);
	}

	public async Task<ProcessService?> LoadCoreConfigIsolatedTest(Config config, ProfileItem node, int localPort)
	{
		Config testConfig = JsonUtils.DeepCopy(config) ?? throw new InvalidOperationException("Could not clone settings for isolated connection test.");
		testConfig.TunModeItem.EnableTun = false;
		await _isolatedConfigBuildGate.WaitAsync();
		try
		{
			CoreConfigContextBuilderResult builderResult = await CoreConfigContextBuilder.Build(testConfig, node);
			if (!builderResult.Success)
			{
				return null;
			}
			string fileName = $"configTest{Utils.GetGuid(full: false)}.json";
			string binConfigPath = Utils.GetBinConfigPath(fileName);
			if (!(await CoreConfigHandler.GenerateClientSpeedtestConfig(builderResult.Context, localPort, binConfigPath)).Success)
			{
				return null;
			}
			CoreInfo coreInfo = CoreInfoManager.Instance.GetCoreInfo(builderResult.Context.RunCoreType);
			return await RunProcess(coreInfo, fileName, displayLog: true, mayNeedSudo: false);
		}
		finally
		{
			_isolatedConfigBuildGate.Release();
		}
	}

	public async Task CoreStop()
	{
		try
		{
			_ = 3;
			try
			{
				if (_linuxSudo)
				{
					await CoreAdminManager.Instance.KillProcessAsLinuxSudo();
					_linuxSudo = false;
				}
				if (_processService != null)
				{
					await _processService.StopAsync();
					_processService.Dispose();
					_processService = null;
				}
				if (_processPreService != null)
				{
					await _processPreService.StopAsync();
					_processPreService.Dispose();
					_processPreService = null;
				}
				if (SlipNetManager.Instance.IsRunning || SlipNetManager.Instance.LocalPort > 0)
				{
					await SlipNetManager.Instance.StopAsync();
				}
			}
			catch (Exception ex)
			{
				Logging.SaveLog("CoreHandler", ex);
			}
		}
		finally
		{
			LifecycleGuardManager.Instance.MarkTunOwned(owned: false);
			(bool, string) tuple = await Zapret2Manager.Instance.StopAsync();
			if (!tuple.Item1)
			{
				Logging.SaveLog("Zapret2 cleanup warning: " + tuple.Item2);
			}
		}
	}

	private async Task CoreStart(CoreConfigContext context)
	{
		ProfileItem node = context.Node;
		ECoreType coreType = AppManager.Instance.GetCoreType(node, node.ConfigType);
		CoreInfo coreInfo = CoreInfoManager.Instance.GetCoreInfo(coreType);
		bool displayLog = node.ConfigType != EConfigType.Custom || node.DisplayLog;
		ProcessService processService = await RunProcess(coreInfo, "config.json", displayLog, mayNeedSudo: true, context.IsTunEnabled);
		if (processService != null)
		{
			_processService = processService;
		}
	}

	private async Task CoreStartPreService(CoreConfigContext? preContext)
	{
		ProcessService processService = _processService;
		if (processService == null || processService.HasExited || !(preContext != null))
		{
			return;
		}
		ECoreType preCoreType = preContext?.Node?.CoreType ?? ECoreType.sing_box;
		string binConfigPath = Utils.GetBinConfigPath("configPre.json");
		if ((await CoreConfigHandler.GenerateClientConfig(preContext, binConfigPath)).Success)
		{
			CoreInfo coreInfo = CoreInfoManager.Instance.GetCoreInfo(preCoreType);
			ProcessService processService2 = await RunProcess(coreInfo, "configPre.json", displayLog: true, mayNeedSudo: true, preContext.IsTunEnabled);
			if (processService2 != null)
			{
				_processPreService = processService2;
			}
		}
	}

	private async Task UpdateFunc(bool notify, string msg)
	{
		await (_updateFunc?.Invoke(notify, msg));
	}

	private static async Task WaitForProxyPort(CoreConfigContext? preContext)
	{
		if ((object)preContext == null || !preContext.IsTunEnabled)
		{
			return;
		}
		using CancellationTokenSource rootCts = new CancellationTokenSource(Global.LocalFetch);
		CancellationToken rootToken = rootCts.Token;
		int port = preContext.Node.Port;
		ReadOnlyMemory<byte> greeting = new byte[3] { 5, 1, 0 };
		byte[] buf = new byte[2];
		while (!rootToken.IsCancellationRequested)
		{
			using TcpClient tcp = new TcpClient();
			using CancellationTokenSource attemptCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50L));
			using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(rootToken, attemptCts.Token);
			CancellationToken linkedToken = linkedCts.Token;
			try
			{
				await tcp.ConnectAsync("127.0.0.1", port, linkedToken);
				NetworkStream stream = tcp.GetStream();
				await stream.WriteAsync(greeting, linkedToken);
				if (await stream.ReadAsync(buf.AsMemory(0, 2), linkedToken) == 2 && buf[0] == 5)
				{
					break;
				}
			}
			catch (OperationCanceledException)
			{
				if (!rootToken.IsCancellationRequested)
				{
					continue;
				}
				Logging.SaveLog($"WaitForProxyPort Timeout waiting for proxy port {port} to be ready.");
				break;
			}
			catch (SocketException ex2) when (ex2.SocketErrorCode == SocketError.ConnectionRefused)
			{
				try
				{
					await Task.Delay(50, rootToken);
				}
				catch (OperationCanceledException)
				{
					Logging.SaveLog($"WaitForProxyPort Timeout waiting for proxy port {port} to be ready.");
					break;
				}
			}
			catch
			{
			}
		}
	}

	public static bool ShouldRunAsSudo(bool isTunLaunch, ECoreType? coreType, bool isNonWindows)
	{
		bool flag = isTunLaunch;
		if (flag)
		{
			bool flag2;
			switch (coreType)
			{
			case ECoreType.Xray:
			case ECoreType.mihomo:
			case ECoreType.sing_box:
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag && isNonWindows;
	}

	private async Task<ProcessService?> RunProcess(CoreInfo? coreInfo, string configPath, bool displayLog, bool mayNeedSudo, bool isTunLaunch = false)
	{
		string msg;
		string fileName = CoreInfoManager.Instance.GetCoreExecFile(coreInfo, out msg);
		if (fileName.IsNullOrEmpty())
		{
			await UpdateFunc(notify: false, msg);
			return null;
		}
		try
		{
			if (mayNeedSudo && ShouldRunAsSudo(isTunLaunch, coreInfo.CoreType, Utils.IsNonWindows()))
			{
				_linuxSudo = true;
				await CoreAdminManager.Instance.Init(_config, _updateFunc);
				return await CoreAdminManager.Instance.RunProcessAsLinuxSudo(fileName, coreInfo, configPath);
			}
			return await RunProcessNormal(fileName, coreInfo, configPath, displayLog);
		}
		catch (Exception ex)
		{
			Logging.SaveLog("CoreHandler", ex);
			await UpdateFunc(mayNeedSudo, ex.Message);
			return null;
		}
	}

	private async Task<ProcessService?> RunProcessNormal(string fileName, CoreInfo? coreInfo, string configPath, bool displayLog)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (KeyValuePair<string, string> item in coreInfo.Environment)
		{
			dictionary[item.Key] = string.Format(item.Value, coreInfo.AbsolutePath ? Utils.GetBinConfigPath(configPath).AppendQuotes() : configPath);
		}
		ProcessService procService = new ProcessService(fileName, string.Format(coreInfo.Arguments, coreInfo.AbsolutePath ? Utils.GetBinConfigPath(configPath).AppendQuotes() : configPath), Utils.GetBinConfigPath(), displayLog, redirectInput: false, dictionary, _updateFunc);
		await procService.StartAsync();
		await Task.Delay(100);
		if ((procService == null || procService.HasExited) ? true : false)
		{
			throw new Exception(ResUI.FailedToRunCore);
		}
		AddProcessJob(procService.Handle);
		return procService;
	}

	private void AddProcessJob(nint processHandle)
	{
		if (!Utils.IsWindows())
		{
			return;
		}
		lock (_processJobLock)
		{
			if (_processJob == null)
			{
				_processJob = new WindowsJobService();
			}
			try
			{
				_processJob?.AddProcess(processHandle);
			}
			catch
			{
			}
		}
	}
}
