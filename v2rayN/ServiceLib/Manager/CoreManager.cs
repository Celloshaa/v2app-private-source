namespace ServiceLib.Manager;

/// <summary>
/// Core process processing class
/// </summary>
public class CoreManager
{
    private static readonly Lazy<CoreManager> _instance = new(() => new());
    public static CoreManager Instance => _instance.Value;
    private Config _config;

    [SupportedOSPlatform("windows")]
    private WindowsJobService? _processJob;
    private readonly object _processJobLock = new();
    private static readonly SemaphoreSlim _isolatedConfigBuildGate = new(1, 1);

    private ProcessService? _processService;
    private ProcessService? _processPreService;
    private bool _linuxSudo = false;
    private Func<bool, string, Task>? _updateFunc;
    private const string _tag = "CoreHandler";

    public bool IsRunning => _processService is { HasExited: false };

    private sealed record RuntimeRoute(
        ProcessService Process,
        ProcessService? PreProcess,
        string NodeId,
        string StrategyId,
        bool RequiresSlipNet);

    private RuntimeRoute? _runtimeRoute;

    public CoreManager()
    {
        SlipNetManager.Instance.Exited += (_, _) =>
        {
            var route = Volatile.Read(ref _runtimeRoute);
            if (route?.RequiresSlipNet == true)
            {
                ClearRuntimeRoute(route);
            }
        };
    }

    public string? RunningProfileIndexId => GetRunningRoute()?.NodeId;
    public string? RunningStrategyId => GetRunningRoute()?.StrategyId;

    public bool IsRouteRunning(string nodeId, string strategyId)
    {
        var route = GetRunningRoute();
        return route is not null
            && string.Equals(route.NodeId, nodeId, StringComparison.Ordinal)
            && string.Equals(route.StrategyId, strategyId, StringComparison.Ordinal);
    }

    private RuntimeRoute? GetRunningRoute()
    {
        var route = Volatile.Read(ref _runtimeRoute);
        return route is not null
            && !route.Process.HasExited
            && (route.PreProcess is null || !route.PreProcess.HasExited)
            && (!route.RequiresSlipNet || SlipNetManager.Instance.IsRunning)
                ? route
                : null;
    }

    internal void TrackRuntimeRoute(
        ProcessService process,
        ProcessService? preProcess,
        string nodeId,
        string strategyId,
        bool requiresSlipNet)
    {
        process.Exited += RuntimeProcessExited;
        if (preProcess is not null)
        {
            preProcess.Exited += RuntimeProcessExited;
        }

        var route = new RuntimeRoute(process, preProcess, nodeId, strategyId, requiresSlipNet);
        Volatile.Write(ref _runtimeRoute, route);
        if (GetRunningRoute() is null)
        {
            ClearRuntimeRoute(route);
            return;
        }
        AppEvents.CoreStateChanged.Publish();
    }

    private void RuntimeProcessExited(object? sender, EventArgs e)
    {
        var route = Volatile.Read(ref _runtimeRoute);
        if (route is not null
            && (ReferenceEquals(route.Process, sender) || ReferenceEquals(route.PreProcess, sender)))
        {
            ClearRuntimeRoute(route);
        }
    }

    private void ClearRuntimeRoute(RuntimeRoute route)
    {
        if (ReferenceEquals(Interlocked.CompareExchange(ref _runtimeRoute, null, route), route))
        {
            AppEvents.CoreStateChanged.Publish();
        }
    }

    internal static string ResolveRuntimeStrategyId(ProfileItem node, Config config, string? bypassProfileId)
    {
        if (node.ConfigType == EConfigType.SlipNet)
        {
            return ConnectionLabManager.SlipNetNativeStrategyId;
        }

        if (!bypassProfileId.IsNullOrEmpty() && bypassProfileId != BypassProfileManager.DirectProfileId)
        {
            return bypassProfileId;
        }

        var routeOnly = config.Inbound.FirstOrDefault()?.RouteOnly == true;
        var ipv6 = config.TunModeItem.EnableIPv6Address;
        return (routeOnly, ipv6) switch
        {
            (false, false) => ConnectionLabManager.DirectIpv4NormalStrategyId,
            (false, true) => ConnectionLabManager.DirectIpv6NormalStrategyId,
            (true, false) => ConnectionLabManager.DirectIpv4RouteOnlyStrategyId,
            _ => ConnectionLabManager.DirectIpv6RouteOnlyStrategyId
        };
    }

    public async Task Init(Config config, Func<bool, string, Task> updateFunc)
    {
        _config = config;
        _updateFunc = updateFunc;

        //Copy the bin folder to the storage location (for init)
        if (Environment.GetEnvironmentVariable(Global.LocalAppData) == "1")
        {
            var fromPath = Utils.GetBaseDirectory("bin");
            var toPath = Utils.GetBinPath("");
            if (fromPath != toPath)
            {
                FileUtils.CopyDirectory(fromPath, toPath, true, false);
            }
        }

        if (Utils.IsNonWindows())
        {
            var coreInfo = CoreInfoManager.Instance.GetCoreInfo();
            foreach (var it in coreInfo)
            {
                if (it.CoreType == ECoreType.v2rayN)
                {
                    if (Utils.UpgradeAppExists(out var upgradeFileName))
                    {
                        await Utils.SetLinuxChmod(upgradeFileName);
                    }
                    continue;
                }

                foreach (var name in it.CoreExes)
                {
                    var exe = Utils.GetBinPath(Utils.GetExeName(name), it.CoreType.ToString());
                    if (File.Exists(exe))
                    {
                        await Utils.SetLinuxChmod(exe);
                    }
                }
            }
        }
    }

    internal static CoreConfigContext ApplyStableBypassRuntimePolicy(
        CoreConfigContext context,
        string? bypassProfileId)
    {
        var runtimeNode = ApplyStableRuntimeNodePolicy(context.Node);
        var result = ReferenceEquals(runtimeNode, context.Node)
            ? context
            : context with { Node = runtimeNode };

        var isStableProductPreset = bypassProfileId is BypassProfileManager.ZapretTlsGenericProfileId
            or BypassProfileManager.ZapretTlsWsProfileId;
        if (!isStableProductPreset
            || !string.Equals(runtimeNode.GetNetwork(), nameof(ETransport.xhttp), StringComparison.OrdinalIgnoreCase)
            || context.AppConfig.Inbound.Count == 0)
        {
            return result;
        }

        // W5 final-product acceptance measured both stable r260 presets on XHTTP and found
        // RouteOnly-off more reliable than RouteOnly-on. Apply this as a runtime-only policy
        // so the global Direct/WS baseline remains untouched and no per-profile state leaks.
        var appConfig = JsonUtils.DeepCopy(context.AppConfig)
            ?? throw new InvalidOperationException("Could not clone settings for the stable XHTTP bypass runtime policy.");
        appConfig.Inbound[0].RouteOnly = false;
        appConfig.TunModeItem.EnableIPv6Address = false;
        return result with { AppConfig = appConfig };
    }

    internal static ProfileItem ApplyStableRuntimeNodePolicy(ProfileItem node)
        => ApplyStableRuntimeNodePolicy(node, null);

    internal static ProfileItem ApplyStableRuntimeNodePolicy(
        ProfileItem node,
        IReadOnlyDictionary<string, int>? wsEarlyDataPolicies)
    {
        if (!string.Equals(node.GetNetwork(), nameof(ETransport.ws), StringComparison.OrdinalIgnoreCase))
        {
            return node;
        }

        // Product ED values are bound to the bundled seed's functional configuration identity,
        // not its editable display name. Renaming a profile therefore cannot silently disable a
        // measured runtime policy, while any real transport/config change stops the match.
        var earlyData = wsEarlyDataPolicies is null
            ? PrivateDefaultRuntimePolicyManager.GetWsEarlyData(node)
            : PrivateDefaultRuntimePolicyManager.GetWsEarlyData(node, wsEarlyDataPolicies);
        if (earlyData <= 0)
        {
            return node;
        }

        var runtimeNode = JsonUtils.DeepCopy(node)
            ?? throw new InvalidOperationException("Could not clone the WS node for the runtime Early Data policy.");
        var transport = runtimeNode.GetTransportExtra();
        var updatedPath = ApplyEarlyDataToPath(transport.Path ?? string.Empty, earlyData);
        runtimeNode.SetTransportExtra(transport with { Path = updatedPath });
        return runtimeNode;
    }

    internal static string ApplyEarlyDataToPath(string path, int earlyData)
    {
        if (earlyData <= 0)
        {
            return path;
        }

        var queryIndex = path.IndexOf('?');
        var basePath = queryIndex >= 0 ? path[..queryIndex] : path;
        var query = queryIndex >= 0 ? path[(queryIndex + 1)..] : string.Empty;
        var parts = query
            .Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(part => !part.StartsWith("ed=", StringComparison.OrdinalIgnoreCase))
            .ToList();
        parts.Add($"ed={earlyData}");
        return $"{basePath}?{string.Join("&", parts)}";
    }

    /// <param name="mainContext">Resolved main context (with pre-socks ports already merged if applicable).</param>
    /// <param name="preContext">Optional pre-socks context passed to <see cref="CoreStartPreService"/>.</param>
    public async Task LoadCore(CoreConfigContext? mainContext, CoreConfigContext? preContext, string? bypassProfileIdOverride = null, string? connectionStrategyId = null)
    {
        if (mainContext == null)
        {
            await UpdateFunc(false, ResUI.CheckServerSettings);
            return;
        }

        var node = mainContext.Node;
        var isSlipNet = node.ConfigType == EConfigType.SlipNet;
        var effectiveBypassProfileId = isSlipNet
            ? null
            : bypassProfileIdOverride.IsNullOrEmpty()
                ? BypassProfileManager.Instance.GetEffectiveProfileId(node)
                : bypassProfileIdOverride;
        var runtimeStrategyId = connectionStrategyId ?? ResolveRuntimeStrategyId(node, mainContext.AppConfig, effectiveBypassProfileId);
        var runtimeNodeId = node.IndexId;
        var runContext = isSlipNet
            ? mainContext
            : ApplyStableBypassRuntimePolicy(mainContext, effectiveBypassProfileId);
        var fileName = Utils.GetBinConfigPath(Global.CoreConfigFileName);

        // Preserve the existing behavior for normal profiles: validate/generate before stopping the current core.
        if (!isSlipNet)
        {
            var preflight = await CoreConfigHandler.GenerateClientConfig(runContext, fileName);
            if (preflight.Success != true)
            {
                await UpdateFunc(true, preflight.Msg);
                return;
            }
        }

        await UpdateFunc(false, $"{node.GetSummary()}");
        await UpdateFunc(false, $"{Utils.GetRuntimeInfo()}");
        await UpdateFunc(false, string.Format(ResUI.StartService, DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")));
        await CoreStop();
        await Task.Delay(100);

        if (Utils.IsWindows() && (mainContext?.IsTunEnabled == true || preContext?.IsTunEnabled == true))
        {
            await Task.Delay(100);
            await WindowsUtils.RemoveTunDevice();
            LifecycleGuardManager.Instance.MarkTunOwned(true);
        }

        if (isSlipNet)
        {
            var slipNetStart = await SlipNetManager.Instance.StartAsync(node, UpdateFunc);
            await UpdateFunc(false, slipNetStart.Message);
            if (!slipNetStart.Success)
            {
                await UpdateFunc(true, slipNetStart.Message);
                return;
            }

            runContext = SlipNetManager.CreateBridgeContext(mainContext, slipNetStart.BridgeHost, slipNetStart.LocalPort);
            var bridgeConfig = await CoreConfigHandler.GenerateClientConfig(runContext, fileName);
            if (bridgeConfig.Success != true)
            {
                await SlipNetManager.Instance.StopAsync();
                await UpdateFunc(true, bridgeConfig.Msg);
                return;
            }
            Logging.SaveLog("SlipNet stage=starting_xray");
            await UpdateFunc(false, $"SlipNet stage=starting_xray{Environment.NewLine}");
        }
        else
        {
            var bypassResult = await Zapret2Manager.Instance.StartForNodeAsync(node, effectiveBypassProfileId);
            await UpdateFunc(false, bypassResult.Message);
            if (!bypassResult.Success)
            {
                await UpdateFunc(true, bypassResult.Message);
                return;
            }
        }

        await CoreStart(runContext);
        if (_processService is null)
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
            Logging.SaveLog("SlipNet stage=active");
            await UpdateFunc(false, $"SlipNet stage=active{Environment.NewLine}");
        }

        await WaitForProxyPort(preContext);
        await CoreStartPreService(preContext);

        AppManager.Instance.RunningCoreType = preContext?.RunCoreType ?? runContext.RunCoreType;

        if (_processService is { HasExited: false } process
            && (preContext is null || _processPreService is { HasExited: false }))
        {
            TrackRuntimeRoute(process, _processPreService, runtimeNodeId, runtimeStrategyId, isSlipNet);
        }

        if (_processService != null)
        {
            await UpdateFunc(true, $"{node.GetSummary()}");
        }
    }

    public async Task<ProcessService?> LoadCoreConfigSpeedtest(List<ServerTestItem> selecteds)
    {
        var coreType = selecteds.FirstOrDefault()?.CoreType == ECoreType.sing_box ? ECoreType.sing_box : ECoreType.Xray;
        var fileName = string.Format(Global.CoreSpeedtestConfigFileName, Utils.GetGuid(false));
        var configPath = Utils.GetBinConfigPath(fileName);
        var result = await CoreConfigHandler.GenerateClientSpeedtestConfig(_config, configPath, selecteds, coreType);
        await UpdateFunc(false, result.Msg);
        if (result.Success != true)
        {
            return null;
        }

        await UpdateFunc(false, string.Format(ResUI.StartService, DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")));
        await UpdateFunc(false, configPath);

        var coreInfo = CoreInfoManager.Instance.GetCoreInfo(coreType);
        return await RunProcess(coreInfo, fileName, true, false);
    }

    public async Task<ProcessService?> LoadCoreConfigSpeedtest(ServerTestItem testItem)
    {
        var node = await AppManager.Instance.GetProfileItem(testItem.IndexId);
        if (node is null)
        {
            return null;
        }

        var fileName = string.Format(Global.CoreSpeedtestConfigFileName, Utils.GetGuid(false));
        var configPath = Utils.GetBinConfigPath(fileName);
        var (context, _) = await CoreConfigContextBuilder.Build(_config, node);
        var result = await CoreConfigHandler.GenerateClientSpeedtestConfig(_config, context, testItem, configPath);
        if (result.Success != true)
        {
            return null;
        }

        var coreType = context.RunCoreType;
        var coreInfo = CoreInfoManager.Instance.GetCoreInfo(coreType);
        return await RunProcess(coreInfo, fileName, true, false);
    }

    public async Task<ProcessService?> LoadCoreConfigIsolatedTest(Config config, ProfileItem node, int localPort)
    {
        var testConfig = JsonUtils.DeepCopy(config)
            ?? throw new InvalidOperationException("Could not clone settings for isolated connection test.");
        // Smart Test measures proxy egress through one exact, isolated mixed/SOCKS port.
        // Do not inherit the user's secondary/LAN inbounds: adjacent Smart Test workers may be
        // using those ports, and a bind collision would be a harness error rather than evidence
        // that the underlying configuration is unusable.
        testConfig.TunModeItem.EnableTun = false;

        // Context building touches shared routing/config persistence and is not transaction-safe in
        // parallel. Serialize only this short preparation step; the actual core processes and
        // network probes still run concurrently, matching normal v2rayN speed-test behavior.
        await _isolatedConfigBuildGate.WaitAsync();
        try
        {
            var builderResult = await CoreConfigContextBuilder.Build(testConfig, node);
            if (!builderResult.Success)
            {
                return null;
            }

            var fileName = string.Format(Global.CoreSpeedtestConfigFileName, Utils.GetGuid(false));
            var configPath = Utils.GetBinConfigPath(fileName);
            var result = await CoreConfigHandler.GenerateClientSpeedtestConfig(
                builderResult.Context,
                localPort,
                configPath);
            if (result.Success != true)
            {
                return null;
            }

            var coreInfo = CoreInfoManager.Instance.GetCoreInfo(builderResult.Context.RunCoreType);
            return await RunProcess(coreInfo, fileName, true, false);
        }
        finally
        {
            _isolatedConfigBuildGate.Release();
        }
    }

    public async Task CoreStop()
    {
        var route = Interlocked.Exchange(ref _runtimeRoute, null);
        if (route is not null)
        {
            AppEvents.CoreStateChanged.Publish();
        }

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

            // SlipNet is downstream of Xray. Always stop Xray/pre-core first, then SlipNet.
            if (SlipNetManager.Instance.IsRunning || SlipNetManager.Instance.LocalPort > 0)
            {
                await SlipNetManager.Instance.StopAsync();
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
        finally
        {
            LifecycleGuardManager.Instance.MarkTunOwned(false);
            var bypassStop = await Zapret2Manager.Instance.StopAsync();
            if (!bypassStop.Success)
            {
                Logging.SaveLog($"Zapret2 cleanup warning: {bypassStop.Message}");
            }
        }
    }

    #region Private

    private async Task CoreStart(CoreConfigContext context)
    {
        var node = context.Node;
        var coreType = AppManager.Instance.GetCoreType(node, node.ConfigType);
        var coreInfo = CoreInfoManager.Instance.GetCoreInfo(coreType);

        var displayLog = node.ConfigType != EConfigType.Custom || node.DisplayLog;
        var proc = await RunProcess(coreInfo, Global.CoreConfigFileName, displayLog, true, context.IsTunEnabled);
        if (proc is null)
        {
            return;
        }
        _processService = proc;
    }

    private async Task CoreStartPreService(CoreConfigContext? preContext)
    {
        if (_processService is { HasExited: false } && preContext != null)
        {
            var preCoreType = preContext?.Node?.CoreType ?? ECoreType.sing_box;
            var fileName = Utils.GetBinConfigPath(Global.CorePreConfigFileName);
            var result = await CoreConfigHandler.GenerateClientConfig(preContext, fileName);
            if (result.Success)
            {
                var coreInfo = CoreInfoManager.Instance.GetCoreInfo(preCoreType);
                var proc = await RunProcess(coreInfo, Global.CorePreConfigFileName, true, true, preContext.IsTunEnabled);
                if (proc is null)
                {
                    return;
                }
                _processPreService = proc;
            }
        }
    }

    private async Task UpdateFunc(bool notify, string msg)
    {
        var updateFunc = _updateFunc;
        if (updateFunc is not null)
        {
            await updateFunc(notify, msg);
        }
    }

    private static async Task WaitForProxyPort(CoreConfigContext? preContext)
    {
        if (preContext is null)
        {
            return;
        }
        if (!preContext.IsTunEnabled)
        {
            return;
        }

        using var rootCts = new CancellationTokenSource(Global.LocalFetch);
        var rootToken = rootCts.Token;

        var port = preContext.Node.Port;
        // SOCKS5 client greeting: VER=5, NMETHODS=1, METHOD=0x00 (no auth)
        ReadOnlyMemory<byte> greeting = new byte[] { 0x05, 0x01, 0x00 };
        var buf = new byte[2];

        while (!rootToken.IsCancellationRequested)
        {
            using var tcp = new TcpClient();
            using var attemptCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(rootToken, attemptCts.Token);
            var linkedToken = linkedCts.Token;
            try
            {
                await tcp.ConnectAsync(Global.Loopback, port, linkedToken);
                var stream = tcp.GetStream();

                await stream.WriteAsync(greeting, linkedToken);

                var read = await stream.ReadAsync(buf.AsMemory(0, 2), linkedToken);

                // Server selection: VER=5, METHOD=0x00 — proxy is fully ready
                if (read == 2 && buf[0] == 0x05)
                {
                    return;
                }
            }
            catch (OperationCanceledException)
            {
                if (!rootToken.IsCancellationRequested)
                {
                    continue;
                }
                Logging.SaveLog($"WaitForProxyPort Timeout waiting for proxy port {port} to be ready.");
                return;
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
            {
                // Connection refused, proxy not ready yet, wait 50ms before retrying
                try
                {
                    await Task.Delay(50, rootToken);
                }
                catch (OperationCanceledException)
                {
                    Logging.SaveLog($"WaitForProxyPort Timeout waiting for proxy port {port} to be ready.");
                    return;
                }
            }
            catch
            {
                // Ignore other exceptions and continue
            }
        }
    }

    #endregion Private

    #region Process

    /// <summary>
    ///     Decides whether a core launch must be elevated on non-Windows platforms.
    ///     The TUN state comes from the immutable <see cref="CoreConfigContext" /> snapshot that
    ///     generated the config, never from the live mutable config: the generated config and the
    ///     launch mode must always agree, even if TUN is toggled while a reload is in flight.
    /// </summary>
    public static bool ShouldRunAsSudo(bool isTunLaunch, ECoreType? coreType, bool isNonWindows)
    {
        return isTunLaunch
            && coreType is ECoreType.sing_box or ECoreType.mihomo or ECoreType.Xray
            && isNonWindows;
    }

    private async Task<ProcessService?> RunProcess(CoreInfo? coreInfo, string configPath, bool displayLog, bool mayNeedSudo, bool isTunLaunch = false)
    {
        var fileName = CoreInfoManager.Instance.GetCoreExecFile(coreInfo, out var msg);
        if (fileName.IsNullOrEmpty())
        {
            await UpdateFunc(false, msg);
            return null;
        }

        try
        {
            if (mayNeedSudo
                && ShouldRunAsSudo(isTunLaunch, coreInfo.CoreType, Utils.IsNonWindows()))
            {
                _linuxSudo = true;
                await CoreAdminManager.Instance.Init(_config, _updateFunc);
                return await CoreAdminManager.Instance.RunProcessAsLinuxSudo(fileName, coreInfo, configPath);
            }

            return await RunProcessNormal(fileName, coreInfo, configPath, displayLog);
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            await UpdateFunc(mayNeedSudo, ex.Message);
            return null;
        }
    }

    private async Task<ProcessService?> RunProcessNormal(string fileName, CoreInfo? coreInfo, string configPath, bool displayLog)
    {
        var environmentVars = new Dictionary<string, string>();
        foreach (var kv in coreInfo.Environment)
        {
            environmentVars[kv.Key] = string.Format(kv.Value, coreInfo.AbsolutePath ? Utils.GetBinConfigPath(configPath).AppendQuotes() : configPath);
        }

        var procService = new ProcessService(
            fileName: fileName,
            arguments: string.Format(coreInfo.Arguments, coreInfo.AbsolutePath ? Utils.GetBinConfigPath(configPath).AppendQuotes() : configPath),
            workingDirectory: Utils.GetBinConfigPath(),
            displayLog: displayLog,
            redirectInput: false,
            environmentVars: environmentVars,
            updateFunc: _updateFunc
        );

        await procService.StartAsync();

        await Task.Delay(100);

        if (procService is null or { HasExited: true })
        {
            throw new Exception(ResUI.FailedToRunCore);
        }
        AddProcessJob(procService.Handle);

        return procService;
    }

    private void AddProcessJob(nint processHandle)
    {
        if (Utils.IsWindows())
        {
            lock (_processJobLock)
            {
                _processJob ??= new();
                try
                {
                    _processJob?.AddProcess(processHandle);
                }
                catch { }
            }
        }
    }

    #endregion Process
}
