namespace ServiceLib.Manager;

public sealed class ConnectionLabManager
{
    public const string SlipNetNativeStrategyId = "builtin:slipnet:native:v1";
    public const string DirectIpv4NormalStrategyId = "builtin:direct:ipv6off:normal:v1";
    public const string DirectIpv6NormalStrategyId = "builtin:direct:ipv6on:normal:v1";
    public const string DirectIpv4RouteOnlyStrategyId = "builtin:direct:ipv6off:routeonly:v1";
    public const string DirectIpv6RouteOnlyStrategyId = "builtin:direct:ipv6on:routeonly:v1";

    public static readonly TimeSpan PairTimeout = TimeSpan.FromSeconds(5);

    private static readonly Lazy<ConnectionLabManager> LazyInstance = new(() => new ConnectionLabManager());
    private readonly ConcurrentDictionary<string, ConnectionLabPairResult> _results = new(StringComparer.Ordinal);

    public static ConnectionLabManager Instance => LazyInstance.Value;

    private ConnectionLabManager()
    {
    }

    public IReadOnlyDictionary<string, ConnectionLabPairResult> ResultSnapshot()
        => new Dictionary<string, ConnectionLabPairResult>(_results, StringComparer.Ordinal);

    public ConnectionLabPairResult? GetResult(string nodeId, string strategyId)
        => _results.TryGetValue(ConnectionLabPairResult.MakeKey(nodeId, strategyId), out var result) ? result : null;

    public IReadOnlyList<ConnectionLabNodeItem> BuildMatrix(IEnumerable<ProfileItem> nodes)
        => BuildMatrix(nodes, ResultSnapshot());

    internal static IReadOnlyList<ConnectionLabNodeItem> BuildMatrix(
        IEnumerable<ProfileItem> nodes,
        IReadOnlyDictionary<string, ConnectionLabPairResult>? results)
    {
        return nodes
            .Where(node => !node.IndexId.IsNullOrEmpty())
            .OrderBy(node => node.Remarks, StringComparer.OrdinalIgnoreCase)
            .Select(node => BuildNode(node, results))
            .ToList();
    }

    public async Task<IReadOnlyList<ConnectionLabNodeItem>> LoadMatrixAsync()
    {
        var nodes = await AppManager.Instance.ProfileItems(string.Empty) ?? [];
        return BuildMatrix(nodes);
    }

    public async Task<ConnectionLabRunResult> RunAllAsync(
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress = null,
        ConnectionLabProbeTarget probeTarget = ConnectionLabProbeTarget.Normal)
    {
        var nodes = await AppManager.Instance.ProfileItems(string.Empty) ?? [];
        return await RunAllAsync(nodes, cancellationToken, progress, probeTarget);
    }

    public async Task<ConnectionLabRunResult> RunAllAsync(
        IEnumerable<ProfileItem> nodes,
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress = null,
        ConnectionLabProbeTarget probeTarget = ConnectionLabProbeTarget.Normal)
    {
        var nodeList = nodes.Where(x => !x.IndexId.IsNullOrEmpty()).ToList();
        var pairs = nodeList
            .SelectMany(node => BuildPhase1Strategies(node).Select(strategy => (Node: node, Strategy: strategy)))
            .ToList();

        return await RunPairsAsync(pairs, cancellationToken, progress, probeTarget);
    }

    public async Task<ConnectionLabRunResult> RunNodeAsync(
        ProfileItem node,
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress = null)
    {
        var pairs = BuildPhase1Strategies(node).Select(strategy => (Node: node, Strategy: strategy)).ToList();
        return await RunPairsAsync(pairs, cancellationToken, progress, ConnectionLabProbeTarget.Normal);
    }

    public async Task<ConnectionLabPairResult> RunPairAsync(
        ProfileItem node,
        string strategyId,
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress = null)
    {
        var strategy = BuildPhase1Strategies(node).FirstOrDefault(x => x.StrategyId == strategyId)
            ?? throw new InvalidOperationException("This connection condition is not available for this configuration.");

        var run = await RunPairsAsync([(Node: node, Strategy: strategy)], cancellationToken, progress, ConnectionLabProbeTarget.Normal);
        return run.Results.Single();
    }

    public async Task<(bool Success, string Message)> ConnectPairAsync(string nodeId, string strategyId)
    {
        var node = await AppManager.Instance.GetProfileItem(nodeId);
        if (node is null)
        {
            return (false, "Configuration no longer exists.");
        }

        var strategy = BuildPhase1Strategies(node).FirstOrDefault(x => x.StrategyId == strategyId);
        if (strategy is null)
        {
            return (false, "Connection condition is not available for this configuration.");
        }

        var config = AppManager.Instance.Config;
        var candidateConfig = BuildConfigForStrategy(config, strategy);

        var wasRunning = CoreManager.Instance.IsRunning;
        var previousNode = wasRunning ? await ConfigHandler.GetDefaultServer(config) : null;
        var previousStrategy = previousNode is null || previousNode.ConfigType == EConfigType.SlipNet
            ? BypassProfileManager.DirectProfileId
            : BypassProfileManager.Instance.GetPreferredProfileId(previousNode.IndexId);
        var context = await CoreConfigContextBuilder.BuildAll(candidateConfig, node);
        if (!context.Success)
        {
            return (false, "Configuration validation failed.");
        }

        await CoreManager.Instance.CoreStop();
        await CoreManager.Instance.LoadCore(
            context.MainResult.Context,
            context.PreSocksResult?.Context,
            GetEffectiveBypassId(strategy));

        if (!CoreManager.Instance.IsRunning)
        {
            await RestorePreviousAsync(wasRunning, previousNode, previousStrategy);
            return (false, $"Could not connect: {node.Remarks} → {strategy.StrategyName}");
        }

        if (strategy.HasDirectSettings)
        {
            ApplyDirectSettings(config, strategy);
            BypassProfileManager.Instance.ClearPreferredProfileId(node.IndexId);
            if (await ConfigHandler.SaveConfig(config) != 0)
            {
                await CoreManager.Instance.CoreStop();
                await RestorePreviousAsync(wasRunning, previousNode, previousStrategy);
                return (false, "Connection started, but its Direct settings could not be saved.");
            }
        }
        else if (node.ConfigType != EConfigType.SlipNet)
        {
            // R4-compatible behavior: a Zapret condition must not rewrite the persisted Direct
            // RouteOnly/IPv6 selection. Transport-specific product optimizations are applied only
            // to the cloned runtime context in CoreManager, so switching conditions cannot erase
            // a working Direct fallback.
            BypassProfileManager.Instance.SetPreferredProfileId(node.IndexId, strategy.EffectiveBypassProfileId);
        }

        if (await ConfigHandler.SetDefaultServerIndex(config, node.IndexId) != 0)
        {
            return (true, $"Connected: {node.Remarks} → {strategy.StrategyName}. Selection could not be saved.");
        }

        return strategy.HasDirectSettings
            ? (true, $"Connected: {node.Remarks} → {strategy.StrategyName}. These v2rayN settings are now active.")
            : (true, $"Connected: {node.Remarks} → {strategy.StrategyName}");
    }

    public async Task<(bool Success, string Message)> ConnectBestAsync()
    {
        var best = _results.Values
            .Where(x => x.Status == BypassTestStatus.Pass)
            .OrderBy(x => x.ElapsedMs)
            .ThenByDescending(x => x.TestedAtUtc)
            .FirstOrDefault();

        if (best is null)
        {
            return (false, "No PASS result is available yet. Run Test all connections first.");
        }

        return await ConnectPairAsync(best.NodeId, best.StrategyId);
    }

    public async Task StopAsync()
    {
        await CoreManager.Instance.CoreStop();
    }

    private async Task<ConnectionLabRunResult> RunPairsAsync(
        IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> pairs,
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress,
        ConnectionLabProbeTarget probeTarget)
    {
        var config = AppManager.Instance.Config;
        var wasRunning = CoreManager.Instance.IsRunning;
        var runResults = new ConcurrentDictionary<string, ConnectionLabPairResult>(StringComparer.Ordinal);
        var completedCount = 0;
        var cancelled = false;
        var restored = wasRunning;

        foreach (var pair in pairs)
        {
            progress?.Report(new ConnectionLabProgressUpdate(
                pair.Node.IndexId,
                pair.Strategy.StrategyId,
                ConnectionLabProgressState.Testing,
                0,
                pairs.Count));
        }

        try
        {
            var directPairs = pairs
                .Where(pair => CanRunParallelIsolated(pair.Node, pair.Strategy))
                .ToList();
            var zapretWaves = pairs
                .Where(pair => CanRunParallelZapretWave(pair.Node, pair.Strategy))
                .GroupBy(pair => GetZapretWaveKey(pair.Node, pair.Strategy), StringComparer.Ordinal)
                .Select(group => group.ToList())
                .ToList();
            var exclusivePairs = pairs
                .Where(pair => !CanRunParallelIsolated(pair.Node, pair.Strategy)
                    && !CanRunParallelZapretWave(pair.Node, pair.Strategy))
                .ToList();

            // Direct pairs remain exhaustive and concurrent, but execute by condition.
            // Launching every variant of every node in one burst creates artificial local/core
            // contention and can turn a healthy route into a five-second false TIMEOUT. A
            // condition wave has a semantic boundary (one strategy, all visible profiles), not
            // an arbitrary candidate cap, and matches the robust R4 scheduling shape while each
            // worker still owns an exact isolated endpoint and never restarts the active route.
            var directTask = directPairs.Count > 0
                ? RunParallelDirectWavesAsync(
                    directPairs,
                    pairs.Count,
                    runResults,
                    () => Volatile.Read(ref completedCount),
                    () => Interlocked.Increment(ref completedCount),
                    cancellationToken,
                    progress,
                    probeTarget)
                : Task.CompletedTask;

            if (wasRunning)
            {
                foreach (var pair in zapretWaves.SelectMany(wave => wave).Concat(exclusivePairs))
                {
                    var result = CreateResult(
                        pair.Node,
                        pair.Strategy,
                        BypassTestStatus.Error,
                        0,
                        "Active connection preserved: this shared-state condition needs W2 per-flow isolation before it can be tested without changing the running route.");
                    _results[result.PairKey] = result;
                    runResults[result.PairKey] = result;
                    var completed = Interlocked.Increment(ref completedCount);
                    progress?.Report(new ConnectionLabProgressUpdate(
                        pair.Node.IndexId,
                        pair.Strategy.StrategyId,
                        ConnectionLabProgressState.Completed,
                        completed,
                        pairs.Count,
                        result));
                }

                await directTask;
            }
            else
            {
                // Avoid contaminating isolated Direct measurements with a shared packet filter.
                await directTask;

                foreach (var wave in zapretWaves)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await RunZapretWaveAsync(
                        wave,
                        pairs.Count,
                        runResults,
                        () => Volatile.Read(ref completedCount),
                        () => Interlocked.Increment(ref completedCount),
                        cancellationToken,
                        progress,
                        probeTarget);
                }

                foreach (var pair in exclusivePairs)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    void ReportExclusiveStage(string stage)
                        => progress?.Report(new ConnectionLabProgressUpdate(
                            pair.Node.IndexId,
                            pair.Strategy.StrategyId,
                            ConnectionLabProgressState.Testing,
                            Volatile.Read(ref completedCount),
                            pairs.Count,
                            Stage: stage));
                    var result = await RunPairCoreAsync(
                        pair.Node,
                        pair.Strategy,
                        cancellationToken,
                        probeTarget,
                        ReportExclusiveStage);
                    _results[result.PairKey] = result;
                    runResults[result.PairKey] = result;
                    var completed = Interlocked.Increment(ref completedCount);
                    progress?.Report(new ConnectionLabProgressUpdate(
                        pair.Node.IndexId,
                        pair.Strategy.StrategyId,
                        ConnectionLabProgressState.Completed,
                        completed,
                        pairs.Count,
                        result));
                }
            }
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }
        finally
        {
            if (!wasRunning)
            {
                await CoreManager.Instance.CoreStop();
            }
        }

        if (cancelled)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        var results = pairs
            .Select(pair => runResults.GetValueOrDefault(ConnectionLabPairResult.MakeKey(
                pair.Node.IndexId,
                pair.Strategy.StrategyId)))
            .Where(result => result is not null)
            .Select(result => result!)
            .ToList();
        var passCount = results.Count(x => x.Status == BypassTestStatus.Pass);
        var targetName = probeTarget == ConnectionLabProbeTarget.CloudflareTunnel ? "Cloudflare Tunnel" : "Normal";
        var summary = $"{targetName} Test · {results.Count} connection combinations · {passCount} PASS."
            + (ParallelPairsUsed(pairs)
                ? " Isolated Direct tests ran concurrently by condition; shared packet-filter paths stayed exact until W2 per-flow isolation."
                : string.Empty)
            + (wasRunning
                ? " Existing active connection was preserved without restart."
                : string.Empty);

        return new ConnectionLabRunResult(results, restored, summary);
    }

    private static bool ParallelPairsUsed(
        IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> pairs)
        => pairs.Any(pair => CanRunParallelIsolated(pair.Node, pair.Strategy)
            || CanRunParallelZapretWave(pair.Node, pair.Strategy));

    internal static bool CanRunParallelIsolated(ProfileItem node, ConnectionLabStrategyItem strategy)
    {
        if (!strategy.IsDirect
            || strategy.IsSlipNetNative
            || node.ConfigType is EConfigType.SlipNet or EConfigType.Custom or EConfigType.Outbound)
        {
            return false;
        }

        var coreType = AppManager.Instance.GetCoreType(node, node.ConfigType);
        return coreType is ECoreType.Xray or ECoreType.sing_box;
    }

    internal static bool CanRunParallelZapretWave(ProfileItem node, ConnectionLabStrategyItem strategy)
    {
        if (!BypassProfileManager.IsZapret2Profile(strategy.EffectiveBypassProfileId)
            || strategy.IsSlipNetNative
            || node.ConfigType is EConfigType.SlipNet or EConfigType.Custom or EConfigType.Outbound)
        {
            return false;
        }

        var coreType = AppManager.Instance.GetCoreType(node, node.ConfigType);
        return coreType is ECoreType.Xray or ECoreType.sing_box;
    }

    private static string GetZapretWaveKey(ProfileItem node, ConnectionLabStrategyItem strategy)
    {
        var profileId = strategy.EffectiveBypassProfileId;
        var port = node.Port;
        if (Zapret2ProfileManager.Instance.TryGetProfile(profileId, out var profile)
            && profile.PortMode == "fixed")
        {
            port = profile.FixedPort;
        }
        return $"{profileId}|{port}";
    }

    private static async Task RunParallelDirectWavesAsync(
        IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> pairs,
        int totalCount,
        ConcurrentDictionary<string, ConnectionLabPairResult> runResults,
        Func<int> getCompleted,
        Func<int> incrementCompleted,
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress,
        ConnectionLabProbeTarget probeTarget)
    {
        var waves = pairs
            .GroupBy(pair => pair.Strategy.StrategyId, StringComparer.Ordinal)
            .Select(group => group.ToList())
            .ToList();

        foreach (var wave in waves)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await RunParallelWaveAsync(
                wave,
                totalCount,
                runResults,
                getCompleted,
                incrementCompleted,
                cancellationToken,
                progress,
                probeTarget);
        }
    }

    private static async Task RunParallelWaveAsync(
        IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> wave,
        int totalCount,
        ConcurrentDictionary<string, ConnectionLabPairResult> runResults,
        Func<int> getCompleted,
        Func<int> incrementCompleted,
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress,
        ConnectionLabProbeTarget probeTarget)
    {
        var ports = AllocateParallelTestPorts(wave.Count);
        var tasks = wave.Select((pair, index) => RunParallelPairAsync(
            pair.Node,
            pair.Strategy,
            ports[index],
            totalCount,
            runResults,
            getCompleted,
            incrementCompleted,
            cancellationToken,
            progress,
            probeTarget));
        await Task.WhenAll(tasks);
    }

    private static async Task RunZapretWaveAsync(
        IReadOnlyList<(ProfileItem Node, ConnectionLabStrategyItem Strategy)> wave,
        int totalCount,
        ConcurrentDictionary<string, ConnectionLabPairResult> runResults,
        Func<int> getCompleted,
        Func<int> incrementCompleted,
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress,
        ConnectionLabProbeTarget probeTarget)
    {
        var strategy = wave[0].Strategy;
        var profileId = strategy.EffectiveBypassProfileId;
        foreach (var pair in wave)
        {
            progress?.Report(new ConnectionLabProgressUpdate(
                pair.Node.IndexId,
                pair.Strategy.StrategyId,
                ConnectionLabProgressState.Testing,
                getCompleted(),
                totalCount,
                Stage: "Starting Zapret2 batch"));
        }

        var start = await Zapret2Manager.Instance.StartForNodesAsync(
            wave.Select(pair => pair.Node).ToList(),
            profileId);

        if (!start.Success)
        {
            // DNS/port-specific batch construction can fail for only part of a wave. Fall back to
            // the proven per-pair path so one problematic destination cannot poison other results.
            if (start.Message.Contains("could not resolve", StringComparison.OrdinalIgnoreCase)
                || start.Message.Contains("same effective destination port", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var pair in wave)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    void ReportFallbackStage(string stage)
                        => progress?.Report(new ConnectionLabProgressUpdate(
                            pair.Node.IndexId,
                            pair.Strategy.StrategyId,
                            ConnectionLabProgressState.Testing,
                            getCompleted(),
                            totalCount,
                            Stage: stage));
                    var result = await RunPairCoreAsync(
                        pair.Node,
                        pair.Strategy,
                        cancellationToken,
                        probeTarget,
                        ReportFallbackStage);
                    Instance._results[result.PairKey] = result;
                    runResults[result.PairKey] = result;
                    var completed = incrementCompleted();
                    progress?.Report(new ConnectionLabProgressUpdate(
                        pair.Node.IndexId,
                        pair.Strategy.StrategyId,
                        ConnectionLabProgressState.Completed,
                        completed,
                        totalCount,
                        result));
                }
                return;
            }

            foreach (var pair in wave)
            {
                var result = CreateResult(
                    pair.Node,
                    pair.Strategy,
                    BypassTestStatus.Error,
                    1,
                    $"Smart Test setup error: Zapret2 batch could not start: {start.Message}");
                Instance._results[result.PairKey] = result;
                runResults[result.PairKey] = result;
                var completed = incrementCompleted();
                progress?.Report(new ConnectionLabProgressUpdate(
                    pair.Node.IndexId,
                    pair.Strategy.StrategyId,
                    ConnectionLabProgressState.Completed,
                    completed,
                    totalCount,
                    result));
            }
            return;
        }

        try
        {
            await RunParallelWaveAsync(
                wave,
                totalCount,
                runResults,
                getCompleted,
                incrementCompleted,
                cancellationToken,
                progress,
                probeTarget);
        }
        finally
        {
            var stop = await Zapret2Manager.Instance.StopAsync();
            if (!stop.Success)
            {
                Logging.SaveLog($"Zapret2 batch cleanup warning: {stop.Message}");
            }
        }
    }

    private static IReadOnlyList<int> AllocateParallelTestPorts(int count)
    {
        var ports = new List<int>(count);
        var next = Math.Max(1024, AppManager.Instance.GetLocalPort(EInboundProtocol.speedtest) + 64);
        for (var i = 0; i < count; i++)
        {
            var port = Utils.GetFreePort(next);
            while (ports.Contains(port))
            {
                port = Utils.GetFreePort(port + 1);
            }
            ports.Add(port);
            next = port + 1;
        }
        return ports;
    }

    private static async Task RunParallelPairAsync(
        ProfileItem node,
        ConnectionLabStrategyItem strategy,
        int localPort,
        int totalCount,
        ConcurrentDictionary<string, ConnectionLabPairResult> runResults,
        Func<int> getCompleted,
        Func<int> incrementCompleted,
        CancellationToken cancellationToken,
        IProgress<ConnectionLabProgressUpdate>? progress,
        ConnectionLabProbeTarget probeTarget)
    {
        void ReportStage(string stage)
            => progress?.Report(new ConnectionLabProgressUpdate(
                node.IndexId,
                strategy.StrategyId,
                ConnectionLabProgressState.Testing,
                getCompleted(),
                totalCount,
                Stage: stage));

        ReportStage(strategy.IsDirect ? "Checking isolated Direct route" : "Preparing isolated Zapret route");

        var result = await RunParallelPairCoreAsync(
            node,
            strategy,
            localPort,
            cancellationToken,
            probeTarget,
            ReportStage);
        runResults[result.PairKey] = result;
        Instance._results[result.PairKey] = result;
        var completed = incrementCompleted();
        progress?.Report(new ConnectionLabProgressUpdate(
            node.IndexId,
            strategy.StrategyId,
            ConnectionLabProgressState.Completed,
            completed,
            totalCount,
            result));
    }

    private static async Task<ConnectionLabPairResult> RunParallelPairCoreAsync(
        ProfileItem node,
        ConnectionLabStrategyItem strategy,
        int localPort,
        CancellationToken cancellationToken,
        ConnectionLabProbeTarget probeTarget,
        Action<string>? reportStage = null)
    {
        var stopwatch = Stopwatch.StartNew();
        ProcessService? processService = null;

        try
        {
            reportStage?.Invoke("Checking route isolation");
            if (strategy.IsDirect && await Zapret2Manager.ActiveFilterMayCaptureAsync(node))
            {
                return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                    "Direct test is contaminated by the active Zapret2 destination filter. W2 per-flow isolation is required before this condition can be measured truthfully without changing the running connection.");
            }

            reportStage?.Invoke("Building isolated core configuration");
            var testConfig = BuildConfigForStrategy(AppManager.Instance.Config, strategy);
            var runtimeNode = CoreManager.ApplyStableRuntimeNodePolicy(node);
            processService = await CoreManager.Instance.LoadCoreConfigIsolatedTest(testConfig, runtimeNode, localPort);
            cancellationToken.ThrowIfCancellationRequested();
            if (processService is null or { HasExited: true })
            {
                return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                    "Smart Test harness error: isolated core did not reach running state.");
            }

            reportStage?.Invoke("Waiting for isolated SOCKS endpoint");
            using (var readyCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                readyCts.CancelAfter(PairTimeout);
                try
                {
                    if (!await WaitForSocksPortAsync(localPort, readyCts.Token))
                    {
                        return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                            "Smart Test harness error: isolated SOCKS port did not become ready.");
                    }
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                        "Smart Test harness error: isolated SOCKS port did not become ready within 5 seconds.");
                }
            }

            // The per-pair network timeout starts only after the isolated harness is ready. Time
            // spent behind the serialized config-build gate is local setup time, not evidence that
            // the route itself is dead.
            reportStage?.Invoke(probeTarget == ConnectionLabProbeTarget.CloudflareTunnel
                ? "Probing Cloudflare edge · TCP 7844 + TLS"
                : "Probing Normal egress");
            using var pairCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            pairCts.CancelAfter(PairTimeout);
            var probe = await ProbeTargetAsync(testConfig, localPort, probeTarget, pairCts.Token);
            cancellationToken.ThrowIfCancellationRequested();
            return probe.ElapsedMs > 0
                ? CreateResult(node, strategy, BypassTestStatus.Pass, probe.ElapsedMs, probe.Evidence)
                : CreateResult(node, strategy, probe.FailureStatus, stopwatch.ElapsedMilliseconds, probe.Evidence);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return CreateResult(node, strategy, BypassTestStatus.Timeout, stopwatch.ElapsedMilliseconds,
                "No ping response within 5 seconds.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logging.SaveLog($"Connection Lab parallel node={node.IndexId} strategy={strategy.StrategyId}", ex);
            return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                $"Smart Test harness error ({ex.GetType().Name}).");
        }
        finally
        {
            if (processService is not null)
            {
                await processService.StopAsync();
                processService.Dispose();
            }
        }
    }

    private static async Task<bool> WaitForSocksPortAsync(int port, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var tcp = new TcpClient();
                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attemptCts.CancelAfter(TimeSpan.FromMilliseconds(100));
                await tcp.ConnectAsync(Global.Loopback, port, attemptCts.Token);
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

    private static async Task<ConnectionLabPairResult> RunPairCoreAsync(
        ProfileItem node,
        ConnectionLabStrategyItem strategy,
        CancellationToken cancellationToken,
        ConnectionLabProbeTarget probeTarget,
        Action<string>? reportStage = null)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            reportStage?.Invoke(BypassProfileManager.IsZapret2Profile(strategy.EffectiveBypassProfileId)
                ? "Preparing Zapret2 runtime"
                : "Preparing connection runtime");
            var testConfig = BuildConfigForStrategy(AppManager.Instance.Config, strategy);

            reportStage?.Invoke("Validating core configuration");
            var runtimeNode = CoreManager.ApplyStableRuntimeNodePolicy(node);
            var context = await CoreConfigContextBuilder.BuildAll(testConfig, runtimeNode);
            if (!context.Success)
            {
                return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                    "Smart Test setup error: configuration validation failed.");
            }

            reportStage?.Invoke("Starting core");
            await CoreManager.Instance.LoadCore(
                context.MainResult.Context,
                context.PreSocksResult?.Context,
                GetEffectiveBypassId(strategy));

            cancellationToken.ThrowIfCancellationRequested();
            if (!CoreManager.Instance.IsRunning)
            {
                return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                    "Smart Test harness error: core did not reach running state.");
            }

            var port = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
            reportStage?.Invoke("Waiting for SOCKS endpoint");
            using (var readyCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                readyCts.CancelAfter(PairTimeout);
                try
                {
                    if (!await WaitForSocksPortAsync(port, readyCts.Token))
                    {
                        return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                            "Smart Test harness error: SOCKS port did not become ready.");
                    }
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                        "Smart Test harness error: SOCKS port did not become ready within 5 seconds.");
                }
            }

            // Shared/Zapret startup is local harness setup. Apply the five-second route budget
            // only after the core and its SOCKS endpoint are ready, matching isolated Direct.
            reportStage?.Invoke(probeTarget == ConnectionLabProbeTarget.CloudflareTunnel
                ? "Probing Cloudflare edge · TCP 7844 + TLS"
                : "Probing Normal egress");
            using var pairCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            pairCts.CancelAfter(PairTimeout);
            var probe = await ProbeTargetAsync(testConfig, port, probeTarget, pairCts.Token);
            cancellationToken.ThrowIfCancellationRequested();
            return probe.ElapsedMs > 0
                ? CreateResult(node, strategy, BypassTestStatus.Pass, probe.ElapsedMs, probe.Evidence)
                : CreateResult(node, strategy, probe.FailureStatus, stopwatch.ElapsedMilliseconds, probe.Evidence);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return CreateResult(node, strategy, BypassTestStatus.Timeout, stopwatch.ElapsedMilliseconds,
                "No ping response within 5 seconds.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logging.SaveLog($"Connection Lab node={node.IndexId} strategy={strategy.StrategyId}", ex);
            return CreateResult(node, strategy, BypassTestStatus.Error, stopwatch.ElapsedMilliseconds,
                $"Smart Test harness error ({ex.GetType().Name}).");
        }
        finally
        {
            await CoreManager.Instance.CoreStop();
        }
    }

    private static async Task<(int ElapsedMs, string Evidence, BypassTestStatus FailureStatus)> ProbeTargetAsync(
        Config config,
        int port,
        ConnectionLabProbeTarget probeTarget,
        CancellationToken cancellationToken)
    {
        if (probeTarget == ConnectionLabProbeTarget.Normal)
        {
            var pingMs = await ProbeQuickPingAsync(config, port, cancellationToken);
            return pingMs > 0
                ? (pingMs, "Normal real ping succeeded through isolated local SOCKS.", BypassTestStatus.Fail)
                : (0, "Normal real ping produced no usable HTTP response through isolated local SOCKS.", BypassTestStatus.Fail);
        }

        return await ProbeCloudflareTunnelAsync(config, port, cancellationToken);
    }

    internal static async Task<int> ProbeQuickPingAsync(Config config, CancellationToken cancellationToken)
    {
        var port = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
        return await ProbeQuickPingAsync(config, port, cancellationToken);
    }

    internal static async Task<int> ProbeQuickPingAsync(Config config, int port, CancellationToken cancellationToken)
    {
        // Keep Smart Test delay semantics aligned with ordinary v2rayN Real Ping: two HTTP probes
        // through one SOCKS-backed HttpClient and report the faster response. The outer pair token
        // still enforces the <=5s hard budget for the whole condition test.
        var proxy = new WebProxy($"socks5://{Global.Loopback}:{port}");
        return await ConnectionHandler.GetRealPingTime(proxy, config.SpeedTestItem.SpeedPingTestUrl, cancellationToken);
    }

    private static async Task<(int ElapsedMs, string Evidence, BypassTestStatus FailureStatus)> ProbeCloudflareTunnelAsync(
        Config config,
        int socksPort,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<(string Host, int Port)> targets;
        try
        {
            targets = ParseCloudflareTunnelTargets(config.SpeedTestItem.CloudflareTunnelTestTargets);
        }
        catch (FormatException ex)
        {
            return (0, $"Cloudflare Tunnel Test settings error: {ex.Message}", BypassTestStatus.Error);
        }

        var endpoints = new List<(string Host, int Port, IPAddress Address)>();
        foreach (var target in targets)
        {
            var addresses = await Dns.GetHostAddressesAsync(target.Host).WaitAsync(cancellationToken);
            endpoints.AddRange(addresses
                .Where(address => address.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6)
                .Distinct()
                .Select(address => (target.Host, target.Port, address)));
        }

        if (endpoints.Count == 0)
        {
            return (0, "Configured Cloudflare Tunnel targets resolved to no usable IP endpoints.", BypassTestStatus.Fail);
        }

        var tasks = endpoints.Select(endpoint =>
            ProbeCloudflareEdgeTwiceAsync(socksPort, endpoint.Host, endpoint.Port, endpoint.Address, cancellationToken));
        var measurements = await Task.WhenAll(tasks);
        var passed = measurements.Where(x => x.ElapsedMs > 0).ToList();
        if (passed.Count == 0)
        {
            return (0, $"Cloudflare Tunnel transport failed for all {measurements.Length} resolved endpoints from {targets.Count} configured targets.", BypassTestStatus.Fail);
        }

        var fastest = passed.Min(x => x.ElapsedMs);
        var targetsReached = passed.Select(x => $"{x.Host}:{x.Port}").Distinct(StringComparer.OrdinalIgnoreCase).Count();
        return (fastest,
            $"Cloudflare Tunnel transport reached {passed.Count}/{measurements.Length} resolved endpoints across {targetsReached}/{targets.Count} configured targets; fastest {fastest} ms. Concrete edge IP + configured target SNI was used so RouteOnly can be measured without destination re-resolution.",
            BypassTestStatus.Fail);
    }

    internal static IReadOnlyList<(string Host, int Port)> ParseCloudflareTunnelTargets(string value)
    {
        var rawTargets = (value ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (rawTargets.Length == 0)
        {
            throw new FormatException("enter at least one host:port target in Settings.");
        }

        var targets = new List<(string Host, int Port)>();
        foreach (var raw in rawTargets)
        {
            if (!Uri.TryCreate($"tcp://{raw}", UriKind.Absolute, out var uri)
                || uri.Host.IsNullOrEmpty()
                || uri.Port is <= 0 or > 65535)
            {
                throw new FormatException($"'{raw}' is not a valid host:port target.");
            }

            var target = (uri.Host, uri.Port);
            if (!targets.Any(x => string.Equals(x.Host, target.Host, StringComparison.OrdinalIgnoreCase) && x.Port == target.Port))
            {
                targets.Add(target);
            }
        }

        return targets;
    }

    private static async Task<(string Host, int Port, int ElapsedMs)> ProbeCloudflareEdgeTwiceAsync(
        int socksPort,
        string host,
        int targetPort,
        IPAddress address,
        CancellationToken cancellationToken)
    {
        var successful = new List<int>(2);
        try
        {
            var first = await ProbeCloudflareEdgeOnceAsync(socksPort, host, targetPort, address, cancellationToken);
            if (first > 0)
            {
                successful.Add(first);
            }

            await Task.Delay(100, cancellationToken);

            var second = await ProbeCloudflareEdgeOnceAsync(socksPort, host, targetPort, address, cancellationToken);
            if (second > 0)
            {
                successful.Add(second);
            }
        }
        catch (OperationCanceledException)
        {
            // The pair deadline may expire while a slower edge is still on its second attempt.
            // Preserve any successful measurement already produced by this endpoint so one slow
            // edge cannot erase faster concurrent successes. The caller separately re-checks the
            // original user cancellation token before accepting a result.
        }

        return (host, targetPort, successful.Count == 0 ? 0 : successful.Min());
    }

    private static async Task<int> ProbeCloudflareEdgeOnceAsync(
        int socksPort,
        string host,
        int targetPort,
        IPAddress address,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        using var tcp = new TcpClient(AddressFamily.InterNetwork);
        await tcp.ConnectAsync(IPAddress.Loopback, socksPort, cancellationToken);
        using var stream = tcp.GetStream();

        await stream.WriteAsync(new byte[] { 0x05, 0x01, 0x00 }, cancellationToken);
        var greeting = new byte[2];
        await ReadExactAsync(stream, greeting, cancellationToken);
        if (greeting[0] != 0x05 || greeting[1] != 0x00)
        {
            return 0;
        }

        var addressBytes = address.GetAddressBytes();
        var atyp = address.AddressFamily == AddressFamily.InterNetwork ? (byte)0x01 : (byte)0x04;
        var request = new byte[4 + addressBytes.Length + 2];
        request[0] = 0x05;
        request[1] = 0x01;
        request[2] = 0x00;
        request[3] = atyp;
        Buffer.BlockCopy(addressBytes, 0, request, 4, addressBytes.Length);
        request[^2] = (byte)(targetPort >> 8);
        request[^1] = (byte)(targetPort & 0xff);
        await stream.WriteAsync(request, cancellationToken);
        if (!await ReadSocksConnectReplyAsync(stream, cancellationToken))
        {
            return 0;
        }

        var sawExpectedCloudflareCertificate = false;
        using var tls = new System.Net.Security.SslStream(stream, false, (_, certificate, _, _) =>
        {
            if (certificate is null)
            {
                return false;
            }

            using var certificate2 = System.Security.Cryptography.X509Certificates.X509CertificateLoader
                .LoadCertificate(certificate.GetRawCertData());
            var now = DateTime.UtcNow;
            sawExpectedCloudflareCertificate =
                certificate2.Subject.Contains("CloudFlare Origin Certificate", StringComparison.OrdinalIgnoreCase)
                && certificate2.Issuer.Contains("CloudFlare Origin SSL", StringComparison.OrdinalIgnoreCase)
                && certificate2.NotBefore.ToUniversalTime() <= now
                && certificate2.NotAfter.ToUniversalTime() >= now;
            return sawExpectedCloudflareCertificate;
        });

        try
        {
            await tls.AuthenticateAsClientAsync(new System.Net.Security.SslClientAuthenticationOptions
            {
                TargetHost = host,
                EnabledSslProtocols = System.Security.Authentication.SslProtocols.Tls12
                    | System.Security.Authentication.SslProtocols.Tls13,
                CertificateRevocationCheckMode =
                    System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck
            }, cancellationToken);
        }
        catch (System.Security.Authentication.AuthenticationException) when (sawExpectedCloudflareCertificate)
        {
            // Reaching the authenticated Cloudflare connector boundary is sufficient for this
            // transport-path measurement. V2App never copies Developer connector credentials.
        }

        return sawExpectedCloudflareCertificate ? (int)Math.Max(1, stopwatch.ElapsedMilliseconds) : 0;
    }

    private static async Task<bool> ReadSocksConnectReplyAsync(
        NetworkStream stream,
        CancellationToken cancellationToken)
    {
        var header = new byte[4];
        await ReadExactAsync(stream, header, cancellationToken);
        if (header[0] != 0x05 || header[1] != 0x00)
        {
            return false;
        }

        var addressLength = header[3] switch
        {
            0x01 => 4,
            0x04 => 16,
            0x03 => -1,
            _ => 0
        };
        if (addressLength == 0)
        {
            return false;
        }
        if (addressLength < 0)
        {
            var length = new byte[1];
            await ReadExactAsync(stream, length, cancellationToken);
            addressLength = length[0];
        }

        await ReadExactAsync(stream, new byte[addressLength + 2], cancellationToken);
        return true;
    }

    private static async Task ReadExactAsync(
        Stream stream,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer[offset..], cancellationToken);
            if (read <= 0)
            {
                throw new EndOfStreamException("SOCKS/TLS probe closed before the expected response was complete.");
            }
            offset += read;
        }
    }

    private static async Task<bool> RestorePreviousAsync(
        bool wasRunning,
        ProfileItem? previousNode,
        string previousStrategy)
    {
        if (!wasRunning || previousNode is null)
        {
            return false;
        }

        try
        {
            var restore = await CoreConfigContextBuilder.BuildAll(AppManager.Instance.Config, previousNode);
            if (!restore.Success)
            {
                return false;
            }

            await CoreManager.Instance.LoadCore(
                restore.MainResult.Context,
                restore.PreSocksResult?.Context,
                previousNode.ConfigType == EConfigType.SlipNet ? null : previousStrategy);
            return CoreManager.Instance.IsRunning;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Connection Lab restore", ex);
            return false;
        }
    }

    private static ConnectionLabNodeItem BuildNode(
        ProfileItem node,
        IReadOnlyDictionary<string, ConnectionLabPairResult>? results)
    {
        var isSlipNet = node.ConfigType == EConfigType.SlipNet;
        var transport = GetDisplayTransport(node);
        var isDomain = !isSlipNet
            && !node.Address.IsNullOrEmpty()
            && !IPAddress.TryParse(node.Address, out _);

        var rawStrategies = BuildPhase1Strategies(node);
        var passed = rawStrategies
            .Select(strategy => results?.GetValueOrDefault(strategy.PairKey))
            .Where(result => result?.Status == BypassTestStatus.Pass)
            .OrderBy(result => result!.ElapsedMs)
            .FirstOrDefault();

        var strategies = rawStrategies
            .Select(strategy =>
            {
                var result = results?.GetValueOrDefault(strategy.PairKey);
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
                    Status = result?.Status,
                    ElapsedMs = result?.ElapsedMs,
                    Evidence = result?.Evidence ?? "Not tested",
                    TestedAtUtc = result?.TestedAtUtc,
                    IsBest = passed is not null && result?.PairKey == passed.PairKey
                };
            })
            .ToList();

        return new ConnectionLabNodeItem
        {
            NodeId = node.IndexId,
            Remarks = node.Remarks.IsNullOrEmpty() ? "(unnamed)" : node.Remarks,
            Protocol = node.ConfigType.ToString(),
            Transport = isSlipNet ? "native" : transport,
            Security = isSlipNet
                ? "SlipNet"
                : node.StreamSecurity.IsNullOrEmpty() ? "none" : node.StreamSecurity,
            AddressKind = isSlipNet
                ? "opaque"
                : IPAddress.TryParse(node.Address, out var parsed)
                    ? parsed.AddressFamily == AddressFamily.InterNetworkV6 ? "IPv6" : "IPv4"
                    : "Domain",
            IsDomainBased = isDomain,
            IsSlipNet = isSlipNet,
            CanResolveDomains = DomainCandidateResolverManager.Instance.CanResolve(node),
            CanScanSlipNet = isSlipNet,
            Strategies = strategies
        };
    }

    internal static string GetActiveStrategyId(ProfileItem node, Config config)
    {
        if (node.ConfigType == EConfigType.SlipNet)
        {
            return SlipNetNativeStrategyId;
        }

        var preferred = BypassProfileManager.Instance.GetPreferredProfileId(node.IndexId);
        if (preferred != BypassProfileManager.DirectProfileId)
        {
            return preferred;
        }

        var routeOnly = config.Inbound.FirstOrDefault()?.RouteOnly == true;
        var ipv6 = config.TunModeItem.EnableIPv6Address;
        return (routeOnly, ipv6) switch
        {
            (false, false) => DirectIpv4NormalStrategyId,
            (false, true) => DirectIpv6NormalStrategyId,
            (true, false) => DirectIpv4RouteOnlyStrategyId,
            _ => DirectIpv6RouteOnlyStrategyId
        };
    }

    internal static IReadOnlyList<ConnectionLabStrategyItem> BuildPhase1Strategies(ProfileItem node)
    {
        if (node.ConfigType == EConfigType.SlipNet)
        {
            return
            [
                new()
                {
                    NodeId = node.IndexId,
                    StrategyId = SlipNetNativeStrategyId,
                    StrategyName = "SlipNet · Native",
                    IsSlipNetNative = true
                }
            ];
        }

        // R4 connectivity contract: keep every proven Xray Direct fallback visible.
        // W3/W4/W5 measurements may rank a preferred condition, but they must not collapse this
        // RouteOnly x IPv6 surface because access-path behavior changes over time.
        var items = new List<ConnectionLabStrategyItem>();
        if (node.CoreType == ECoreType.sing_box)
        {
            items.Add(BuildDirect(node, DirectIpv4NormalStrategyId, "Direct · IPv4", false, false));
        }
        else
        {
            items.AddRange(
            [
                BuildDirect(node, DirectIpv4NormalStrategyId, "Direct · IPv6 off · Normal", false, false),
                BuildDirect(node, DirectIpv6NormalStrategyId, "Direct · IPv6 on · Normal", false, true),
                BuildDirect(node, DirectIpv4RouteOnlyStrategyId, "Direct · IPv6 off · Route-only", true, false),
                BuildDirect(node, DirectIpv6RouteOnlyStrategyId, "Direct · IPv6 on · Route-only", true, true)
            ]);
        }

        if (!BypassProfileManager.IsPhase1ZapretEligibleNode(node))
        {
            return items;
        }

        foreach (var profileId in new[]
                 {
                     BypassProfileManager.ZapretTlsGenericProfileId,
                     BypassProfileManager.ZapretTlsWsProfileId
                 })
        {
            if (Zapret2ProfileManager.Instance.TryGetProfile(profileId, out var profile))
            {
                items.Add(new ConnectionLabStrategyItem
                {
                    NodeId = node.IndexId,
                    StrategyId = profile.Id,
                    StrategyName = profile.Name,
                    EffectiveBypassProfileId = profile.Id
                });
            }
        }

        return items;
    }

    private static ConnectionLabStrategyItem BuildDirect(
        ProfileItem node,
        string strategyId,
        string name,
        bool routeOnly,
        bool enableIPv6Address)
    {
        return new ConnectionLabStrategyItem
        {
            NodeId = node.IndexId,
            StrategyId = strategyId,
            StrategyName = name,
            EffectiveBypassProfileId = BypassProfileManager.DirectProfileId,
            IsDirect = true,
            RouteOnly = routeOnly,
            EnableIPv6Address = enableIPv6Address
        };
    }

    internal static Config BuildConfigForStrategy(Config source, ConnectionLabStrategyItem strategy)
    {
        var config = JsonUtils.DeepCopy(source)
            ?? throw new InvalidOperationException("Could not clone v2rayN settings for Connection Lab.");

        ApplyDirectSettings(config, strategy);
        return config;
    }

    internal static void ApplyDirectSettings(Config config, ConnectionLabStrategyItem strategy)
    {
        if (!strategy.HasDirectSettings)
        {
            return;
        }

        config.TunModeItem.EnableIPv6Address = strategy.EnableIPv6Address!.Value;
        if (config.Inbound.Count == 0)
        {
            throw new InvalidOperationException("v2rayN inbound settings are missing.");
        }
        config.Inbound[0].RouteOnly = strategy.RouteOnly!.Value;
    }

    private static string? GetEffectiveBypassId(ConnectionLabStrategyItem strategy)
    {
        if (strategy.IsSlipNetNative)
        {
            return null;
        }

        return strategy.EffectiveBypassProfileId.IsNullOrEmpty()
            ? BypassProfileManager.DirectProfileId
            : strategy.EffectiveBypassProfileId;
    }

    internal static string GetDisplayTransport(ProfileItem node)
    {
        var network = node.GetNetwork();
        if (!network.IsNullOrEmpty() && Enum.TryParse<ETransport>(network, true, out var parsed))
        {
            return parsed.ToString();
        }

        return network.IsNullOrEmpty() ? "unknown" : network;
    }

    private static ConnectionLabPairResult CreateResult(
        ProfileItem node,
        ConnectionLabStrategyItem strategy,
        BypassTestStatus status,
        long elapsedMs,
        string evidence)
    {
        return new ConnectionLabPairResult(
            node.IndexId,
            node.Remarks.IsNullOrEmpty() ? "(unnamed)" : node.Remarks,
            strategy.StrategyId,
            strategy.StrategyName,
            status,
            elapsedMs,
            evidence,
            DateTimeOffset.UtcNow);
    }
}
