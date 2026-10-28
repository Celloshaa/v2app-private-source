namespace ServiceLib.Manager;

/// <summary>
/// W2 exhaustive Zapret2 evaluator. All strategy workers own disjoint relay source ports and
/// isolated Xray/sing-box SOCKS listeners. No first-success stop or strategy-count budget exists.
/// </summary>
public sealed class Zapret2OptimizationManager
{
    public const int DefaultRepetitions = 3;
    internal const int QualityProbeConcurrency = 16;
    internal const int ThroughputProbeConcurrency = 8;
    private static readonly TimeSpan ProbeDeadline = TimeSpan.FromSeconds(5);
    private static readonly Lazy<Zapret2OptimizationManager> LazyInstance = new(() => new());

    public static Zapret2OptimizationManager Instance => LazyInstance.Value;

    private Zapret2OptimizationManager()
    {
    }

    public Task<Zapret2OptimizationRunResult> RunAsync(
        ProfileItem node,
        int repetitions = DefaultRepetitions,
        CancellationToken cancellationToken = default,
        IProgress<Zapret2OptimizationProgress>? progress = null)
        => RunStrategiesAsync(node, Zapret2OptimizationCatalog.BuildTlsForceSpace(), repetitions, cancellationToken, progress);

    internal async Task<Zapret2OptimizationRunResult> RunStrategiesAsync(
        ProfileItem node,
        IReadOnlyList<Zapret2OptimizationStrategy> strategies,
        int repetitions,
        CancellationToken cancellationToken = default,
        IProgress<Zapret2OptimizationProgress>? progress = null)
    {
        if (!Utils.IsWindows())
        {
            throw new PlatformNotSupportedException("W2 live Zapret2 optimization requires Windows/WinDivert.");
        }
        if (repetitions <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(repetitions));
        }
        if (strategies.Count == 0)
        {
            return new([], string.Empty, repetitions, "No W2 strategies selected.");
        }
        if (!BypassProfileManager.IsPhase1ZapretEligibleNode(node))
        {
            throw new InvalidOperationException("The selected configuration is not eligible for Zapret2 TLS optimization.");
        }
        if (await Zapret2Manager.ActiveBroadFilterWouldContaminateAsync(node))
        {
            var contaminated = strategies.Select(strategy => Unsupported(
                strategy,
                "Active broad Zapret2 filter overlaps this endpoint. W2 preserved the running connection and refused a contaminated measurement; switch the active route away from this overlapping broad filter before live optimization."))
                .ToList();
            return new(contaminated, node.Address + ":" + node.Port, repetitions,
                "All selected strategies were explicitly accounted for as contaminated; none were silently skipped or falsely measured.");
        }

        var remoteAddress = await ResolveCurrentEndpointAsync(node.Address, cancellationToken)
            ?? throw new InvalidOperationException("The selected configuration has no currently resolvable TCP endpoint.");
        var plans = new List<Plan>(strategies.Count);
        var unsupported = new List<Zapret2OptimizationResult>();

        try
        {
            foreach (var strategy in strategies)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Zapret2FlowRelay? relay = null;
                try
                {
                    // One owned outbound flow per synchronized TTFB round plus one throughput flow
                    // and spare capacity for startup/retry. All ports are reserved before WinDivert
                    // starts and become the per-flow ownership identity for this strategy.
                    relay = Zapret2FlowRelay.Reserve(remoteAddress, node.Port, repetitions + 3);
                    var relayNode = Zapret2RelayNodeBuilder.Build(node, relay.ListenPort);
                    var prepared = Zapret2Manager.Instance.PrepareOptimizationSession(
                        node,
                        strategy,
                        remoteAddress,
                        relay.SourcePorts);
                    if (prepared.Pending is null)
                    {
                        await relay.DisposeAsync();
                        unsupported.Add(Unsupported(strategy, prepared.Message));
                        continue;
                    }
                    plans.Add(new(strategy, relay, relayNode, prepared.Pending));
                }
                catch (Exception ex)
                {
                    if (relay is not null)
                    {
                        await relay.DisposeAsync();
                    }
                    unsupported.Add(Unsupported(strategy, $"Preparation error: {ex.GetType().Name}: {ex.Message}"));
                }
            }

            var batch = await Zapret2Manager.Instance.StartOptimizationSessionsAsync(
                plans.Select(x => x.Pending).ToList(),
                cancellationToken);
            if (plans.Count > 0 && batch.Sessions.Count != plans.Count)
            {
                var failed = plans.Select(plan => Unsupported(plan.Strategy, $"Batch start failed: {batch.Message}")).ToList();
                return FinalizeRun([.. unsupported, .. failed], remoteAddress, node.Port, repetitions,
                    "W2 batch could not start; no strategy was silently omitted.");
            }

            var handles = batch.Sessions.ToList();
            try
            {
                foreach (var plan in plans)
                {
                    plan.Relay.Start();
                    progress?.Report(new(plan.Strategy.Id, plan.Strategy.Name, "TESTING", 0, plans.Count));
                }

                var localPortLeases = AllocateLocalPortLeases(plans.Count);
                RuntimePreparation[] preparations;
                try
                {
                    preparations = await Task.WhenAll(plans.Select((plan, index) =>
                        PrepareRuntimeAsync(plan, localPortLeases[index], repetitions, cancellationToken)));
                }
                finally
                {
                    foreach (var lease in localPortLeases)
                    {
                        lease.Dispose();
                    }
                }
                var runtimes = preparations.Where(x => x.Runtime is not null).Select(x => x.Runtime!).ToList();
                unsupported.AddRange(preparations.Where(x => x.Error is not null).Select(x => x.Error!));

                try
                {
                    // Three synchronized matrix-wide rounds are faster and more comparable than
                    // letting each strategy run all repetitions serially on its own timeline.
                    for (var round = 0; round < repetitions; round++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var offset = runtimes.Count == 0
                            ? 0
                            : (round * QualityProbeConcurrency) % runtimes.Count;
                        var ordered = runtimes.Skip(offset).Concat(runtimes.Take(offset)).ToList();
                        using var gate = new SemaphoreSlim(Math.Min(QualityProbeConcurrency, Math.Max(1, ordered.Count)));
                        var samples = await Task.WhenAll(ordered.Select(async runtime =>
                        {
                            await gate.WaitAsync(cancellationToken);
                            try
                            {
                                var value = await MeasureTtfbAsync(
                                    runtime.Proxy,
                                    AppManager.Instance.Config.SpeedTestItem.SpeedPingTestUrl,
                                    cancellationToken);
                                return (Runtime: runtime, Value: value);
                            }
                            finally
                            {
                                gate.Release();
                            }
                        }));
                        foreach (var sample in samples)
                        {
                            if (sample.Value > 0)
                            {
                                sample.Runtime.Ttfb.Add(sample.Value);
                            }
                        }
                    }

                    // Throughput is supporting evidence and gets its own bounded fairness wave so
                    // it cannot distort the TTFB/jitter rounds or saturate one link with 73 downloads.
                    using var throughputGate = new SemaphoreSlim(Math.Min(ThroughputProbeConcurrency, Math.Max(1, runtimes.Count)));
                    var throughput = await Task.WhenAll(runtimes.Select(async runtime =>
                    {
                        if (runtime.Ttfb.Count == 0)
                        {
                            return (double?)null;
                        }
                        await throughputGate.WaitAsync(cancellationToken);
                        try
                        {
                            return await MeasureShortThroughputAsync(
                                runtime.Proxy,
                                AppManager.Instance.Config.SpeedTestItem.SpeedTestUrl,
                                cancellationToken);
                        }
                        finally
                        {
                            throughputGate.Release();
                        }
                    }));

                    var completed = 0;
                    var measured = new List<Zapret2OptimizationResult>(runtimes.Count);
                    for (var i = 0; i < runtimes.Count; i++)
                    {
                        var result = BuildResult(runtimes[i], repetitions, throughput[i]);
                        measured.Add(result);
                        var done = ++completed;
                        progress?.Report(new(
                            runtimes[i].Plan.Strategy.Id,
                            runtimes[i].Plan.Strategy.Name,
                            "COMPLETED",
                            done,
                            plans.Count,
                            result));
                    }

                    return FinalizeRun([.. unsupported, .. measured], remoteAddress, node.Port, repetitions,
                        $"W2 exhaustive run accounted for all {strategies.Count} source-derived strategies in {repetitions} async parallel rounds (quality concurrency {QualityProbeConcurrency}) plus one bounded throughput fairness wave (concurrency {ThroughputProbeConcurrency}).");
                }
                finally
                {
                    await Task.WhenAll(runtimes.Select(StopRuntimeBestEffortAsync));
                }
            }
            finally
            {
                await StopSessionsBestEffortAsync(handles);
            }
        }
        finally
        {
            foreach (var plan in plans)
            {
                await plan.Relay.DisposeAsync();
                TryDelete(plan.Pending.RequestPath);
                TryDelete(plan.Pending.StatePath);
            }
        }
    }

    private static async Task StopSessionsBestEffortAsync(IReadOnlyList<Zapret2TestSessionHandle> sessions)
    {
        if (sessions.Count == 0)
        {
            return;
        }

        try
        {
            var stop = await Zapret2Manager.Instance.StopOptimizationSessionsAsync(sessions);
            if (stop.Success)
            {
                return;
            }
            Logging.SaveLog($"W2 batch cleanup warning: {stop.Message}");
        }
        catch (Exception ex)
        {
            Logging.SaveLog("W2 batch cleanup exception", ex);
        }

        foreach (var session in sessions)
        {
            try
            {
                var fallback = await Zapret2Manager.Instance.StopOptimizationSessionAsync(session);
                if (!fallback.Success)
                {
                    Logging.SaveLog($"W2 per-session cleanup warning: {session.StrategyId}: {fallback.Message}");
                }
            }
            catch (Exception ex)
            {
                Logging.SaveLog($"W2 per-session cleanup exception: {session.StrategyId}", ex);
            }
        }
    }

    private static async Task<RuntimePreparation> PrepareRuntimeAsync(
        Plan plan,
        OwnedLocalPortLease localPortLease,
        int repetitions,
        CancellationToken cancellationToken)
    {
        ProcessService? processService = null;
        try
        {
            localPortLease.ReleaseForHandoff();
            var localPort = localPortLease.Port;
            var config = JsonUtils.DeepCopy(AppManager.Instance.Config)
                ?? throw new InvalidOperationException("Could not clone settings for W2 strategy test.");
            config.TunModeItem.EnableTun = false;
            processService = await CoreManager.Instance.LoadCoreConfigIsolatedTest(config, plan.RelayNode, localPort);
            if (processService is null or { HasExited: true })
            {
                processService?.Dispose();
                return new(null, Unsupported(plan.Strategy, "Isolated core did not reach running state."));
            }
            if (!await WaitForSocksPortAsync(localPort, cancellationToken))
            {
                await processService.StopAsync();
                processService.Dispose();
                return new(null, Unsupported(plan.Strategy, "Isolated SOCKS listener did not become ready."));
            }

            return new(
                new StrategyRuntime(
                    plan,
                    processService,
                    new WebProxy($"socks5://{Global.Loopback}:{localPort}"),
                    new List<double>(repetitions)),
                null);
        }
        catch (OperationCanceledException)
        {
            if (processService is not null)
            {
                await processService.StopAsync();
                processService.Dispose();
            }
            throw;
        }
        catch (Exception ex)
        {
            if (processService is not null)
            {
                await processService.StopAsync();
                processService.Dispose();
            }
            Logging.SaveLog($"W2 strategy preparation={plan.Strategy.Id}", ex);
            return new(null, Unsupported(plan.Strategy, $"Harness error: {ex.GetType().Name}: {ex.Message}"));
        }
    }

    private static Zapret2OptimizationResult BuildResult(
        StrategyRuntime runtime,
        int repetitions,
        double? throughput)
    {
        var successes = runtime.Ttfb.Count;
        var reliability = (double)successes / repetitions;
        var median = Median(runtime.Ttfb);
        var jitter = successes < 2
            ? 0
            : Math.Sqrt(runtime.Ttfb.Sum(x => Math.Pow(x - runtime.Ttfb.Average(), 2)) / successes);
        return new(
            runtime.Plan.Strategy.Id,
            runtime.Plan.Strategy.Name,
            runtime.Plan.Strategy.Family,
            repetitions,
            successes,
            reliability,
            median,
            jitter,
            throughput,
            $"{successes}/{repetitions} successful synchronized-round probes; source ports={string.Join(',', runtime.Plan.Relay.SourcePorts)}; upstream={runtime.Plan.Strategy.SourceEvidence}");
    }

    private static async Task StopRuntimeBestEffortAsync(StrategyRuntime runtime)
    {
        try
        {
            await runtime.ProcessService.StopAsync();
        }
        catch (Exception ex)
        {
            Logging.SaveLog($"W2 core cleanup exception: {runtime.Plan.Strategy.Id}", ex);
        }
        finally
        {
            runtime.ProcessService.Dispose();
        }
    }

    private static async Task<double> MeasureTtfbAsync(IWebProxy proxy, string? url, CancellationToken cancellationToken)
    {
        if (url.IsNullOrEmpty())
        {
            url = Global.SpeedPingTestUrls.First();
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(ProbeDeadline);
        using var handler = new SocketsHttpHandler
        {
            Proxy = proxy,
            UseProxy = true,
            ConnectTimeout = ProbeDeadline
        };
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        var timer = Stopwatch.StartNew();
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            timer.Stop();
            return response.IsSuccessStatusCode ? Math.Max(1, timer.Elapsed.TotalMilliseconds) : 0;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The per-probe deadline is a failed sample, not cancellation of the exhaustive W2 run.
            return 0;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or SocketException)
        {
            return 0;
        }
    }

    private static async Task<double?> MeasureShortThroughputAsync(
        IWebProxy proxy,
        string? url,
        CancellationToken cancellationToken)
    {
        if (url.IsNullOrEmpty())
        {
            return null;
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(ProbeDeadline);
        using var handler = new SocketsHttpHandler
        {
            Proxy = proxy,
            UseProxy = true,
            ConnectTimeout = ProbeDeadline
        };
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, 262143);
        var timer = Stopwatch.StartNew();
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }
            await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
            var buffer = new byte[32768];
            var total = 0;
            while (total < 262144)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, 262144 - total)), deadline.Token);
                if (read == 0)
                {
                    break;
                }
                total += read;
            }
            timer.Stop();
            return total == 0 || timer.Elapsed.TotalSeconds <= 0
                ? null
                : total / 1024d / timer.Elapsed.TotalSeconds;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Throughput is supporting evidence. A short-sample deadline must not erase valid reachability.
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or SocketException)
        {
            return null;
        }
    }

    private static async Task<bool> WaitForSocksPortAsync(int port, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(ProbeDeadline);
        while (!deadline.IsCancellationRequested)
        {
            try
            {
                using var tcp = new TcpClient();
                using var attempt = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
                attempt.CancelAfter(TimeSpan.FromMilliseconds(100));
                await tcp.ConnectAsync(Global.Loopback, port, attempt.Token);
                return true;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
            }
            catch (SocketException)
            {
            }
            await Task.Delay(25, deadline.Token).ContinueWith(_ => { }, CancellationToken.None);
        }
        cancellationToken.ThrowIfCancellationRequested();
        return false;
    }

    internal static IReadOnlyList<OwnedLocalPortLease> AllocateLocalPortLeases(int count)
    {
        var leases = new List<OwnedLocalPortLease>(count);
        var next = Math.Max(1024, AppManager.Instance.GetLocalPort(EInboundProtocol.speedtest) + 512);
        try
        {
            for (var i = 0; i < count; i++)
            {
                var lease = OwnedLocalPortLease.ReservePreferred(next);
                leases.Add(lease);
                next = Math.Min(65535, lease.Port + 1);
            }
            return leases;
        }
        catch
        {
            foreach (var lease in leases)
            {
                lease.Dispose();
            }
            throw;
        }
    }

    private static async Task<IPAddress?> ResolveCurrentEndpointAsync(string address, CancellationToken cancellationToken)
    {
        if (IPAddress.TryParse(address, out var parsed))
        {
            return parsed;
        }
        var addresses = await Dns.GetHostAddressesAsync(address).WaitAsync(cancellationToken);
        // W2 deliberately does not optimize DNS/IP choice; W3 owns that experiment space.
        return addresses.FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork)
            ?? addresses.FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetworkV6);
    }

    private static Zapret2OptimizationRunResult FinalizeRun(
        IReadOnlyList<Zapret2OptimizationResult> results,
        IPAddress address,
        int port,
        int repetitions,
        string prefix)
    {
        var supported = results.Count(x => x.Supported);
        var fullPass = results.Count(x => x.Supported && x.Successes == x.Attempts && x.Attempts > 0);
        return new(results, $"{address}:{port}", repetitions,
            $"{prefix} Supported={supported}; full-reliability={fullPass}; unsupported/error={results.Count - supported}.");
    }

    private static Zapret2OptimizationResult Unsupported(Zapret2OptimizationStrategy strategy, string evidence)
        => new(strategy.Id, strategy.Name, strategy.Family, 0, 0, 0, 0, 0, null, evidence, Supported: false);

    private static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }
        var ordered = values.Order().ToArray();
        var middle = ordered.Length / 2;
        return ordered.Length % 2 == 0
            ? (ordered[middle - 1] + ordered[middle]) / 2d
            : ordered[middle];
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        {
        }
    }

    private sealed record Plan(
        Zapret2OptimizationStrategy Strategy,
        Zapret2FlowRelay Relay,
        ProfileItem RelayNode,
        Zapret2PendingTestSession Pending);

    private sealed record RuntimePreparation(
        StrategyRuntime? Runtime,
        Zapret2OptimizationResult? Error);

    private sealed record StrategyRuntime(
        Plan Plan,
        ProcessService ProcessService,
        IWebProxy Proxy,
        List<double> Ttfb);
}
