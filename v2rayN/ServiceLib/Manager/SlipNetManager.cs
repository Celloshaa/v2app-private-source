namespace ServiceLib.Manager;

public sealed record SlipNetStartResult(bool Success, string BridgeHost, int LocalPort, string Message);

public sealed record SlipNetScanResult(bool Success, int ExitCode, string Output, string Message);

public sealed record SlipNetScanOptions
{
    public bool UseConfig { get; init; } = true;
    public string? Domain { get; init; }
    public string? ResolverFile { get; init; }
    public string? ResolverIp { get; init; }
    public string? ResolverIps { get; init; }
    public int? TimeoutMs { get; init; }
    public int? Concurrency { get; init; }
    public int? DnsPort { get; init; }
    public bool E2E { get; init; }
    public bool E2EOnly { get; init; }
    public string? PublicKey { get; init; }
    public bool NoizDns { get; init; }
    public bool VayDns { get; init; }
    public int? E2EConcurrency { get; init; }
    public int? E2ETimeoutMs { get; init; }
    public string? E2EUrl { get; init; }
    public int? E2EThreshold { get; init; }
    public bool Verify { get; init; }
    public int? PrismTimeoutMs { get; init; }
    public int? Probes { get; init; }
    public int? Threshold { get; init; }
    public int? ResponseSize { get; init; }
    public bool Prefilter { get; init; }
    public int? MaxQuerySize { get; init; }
    public string? OutputPath { get; init; }
}

public sealed class SlipNetManager
{
    public const string PinnedVersion = "v2.5.5";
    public const string BundledResolverSha256 = "6798aaf62ca0af5a17c51557c3f890adc8c6ea5c032f6f1a568178b683302064";
    private const int PreferredPort = 39110;
    private static readonly TimeSpan StartupReadinessTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan SocksProbeAttemptTimeout = TimeSpan.FromMilliseconds(500);
    private static readonly Lazy<SlipNetManager> LazyInstance = new(() => new SlipNetManager());
    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);
    private readonly object _scannerLock = new();
    private readonly WindowsJobService? _ownerJob = CreateOwnerJob();
    private Process? _process;
    private Process? _scannerProcess;
    private Func<bool, string, Task>? _updateFunc;

    public static SlipNetManager Instance => LazyInstance.Value;

    public int LocalPort { get; private set; }

    public event EventHandler? Exited;

    public bool IsRunning
    {
        get
        {
            var process = _process;
            try
            {
                return process is { HasExited: false };
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }
    }

    private static WindowsJobService? CreateOwnerJob()
    {
        return OperatingSystem.IsWindows() ? new WindowsJobService() : null;
    }

    public async Task<SlipNetStartResult> StartAsync(
        ProfileItem node,
        Func<bool, string, Task>? updateFunc = null,
        CancellationToken cancellationToken = default)
    {
        await _lifecycleLock.WaitAsync(cancellationToken);
        try
        {
            await StopProcessOnlyAsync();

            if (node.ConfigType != EConfigType.SlipNet || !SlipNetFmt.IsSupportedUri(node.Address))
            {
                return new(false, Global.Loopback, 0, "SlipNet profile is invalid.");
            }
            if (!Utils.IsWindows())
            {
                return new(false, Global.Loopback, 0, "SlipNet Windows runtime is unavailable on this platform.");
            }

            var runtime = GetRuntimePath();
            if (!File.Exists(runtime))
            {
                return new(false, Global.Loopback, 0, "SlipNet runtime is missing.");
            }

            var extra = node.GetProtocolExtra();
            var listenHost = NormalizeListenHost(extra.SlipNetHost);
            var bridgeHost = ResolveBridgeHost(listenHost);
            _updateFunc = updateFunc;
            using var portLease = extra.SlipNetPort is > 0 and < 65536
                ? OwnedLocalPortLease.ReserveExact(extra.SlipNetPort.Value)
                : OwnedLocalPortLease.ReservePreferred(PreferredPort);
            LocalPort = portLease.Port;
            await EmitStageAsync("starting_slipnet");

            var startInfo = CreateConnectStartInfo(runtime, node, listenHost, LocalPort);
            var process = CreateProcess(startInfo, node.Address, updateFunc);
            process.Exited += (_, _) =>
            {
                if (ReferenceEquals(_process, process))
                {
                    Exited?.Invoke(this, EventArgs.Empty);
                }
            };
            try
            {
                portLease.ReleaseForHandoff();
                if (!process.Start())
                {
                    process.Dispose();
                    return new(false, bridgeHost, 0, "SlipNet process did not start.");
                }
                if (_ownerJob is not null && !_ownerJob.AddProcess(process.Handle))
                {
                    process.Kill(true);
                    process.Dispose();
                    return new(false, bridgeHost, 0, "SlipNet process could not be attached to the app lifetime.");
                }
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                _process = process;
            }
            catch (Exception ex)
            {
                process.Dispose();
                return new(false, bridgeHost, 0, $"SlipNet process start failed ({ex.GetType().Name}).");
            }

            await EmitStageAsync("waiting_slipnet_socks");
            var ready = await WaitForSocksReadyAsync(
                bridgeHost,
                LocalPort,
                StartupReadinessTimeout,
                () => _process is { HasExited: false },
                cancellationToken);

            if (!ready)
            {
                await StopProcessOnlyAsync();
                return new(false, bridgeHost, 0, "SlipNet local SOCKS endpoint did not become ready.");
            }

            await EmitStageAsync("slipnet_ready");
            return new(true, bridgeHost, LocalPort, "SlipNet local SOCKS endpoint is ready.");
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
            if (_process is not null)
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

    public async Task<SlipNetScanResult> ScanAsync(
        ProfileItem node,
        SlipNetScanOptions options,
        Func<string, Task>? onOutput = null,
        CancellationToken cancellationToken = default)
    {
        if (node.ConfigType != EConfigType.SlipNet)
        {
            return new(false, -1, string.Empty, "SlipNet profile is invalid.");
        }
        if (options.UseConfig && !SlipNetFmt.IsSupportedUri(node.Address))
        {
            return new(false, -1, string.Empty, "SlipNet profile is invalid.");
        }
        if (!options.UseConfig && options.Domain.IsNullOrEmpty())
        {
            return new(false, -1, string.Empty, "A scan domain is required when the profile config is not used.");
        }
        if (!Utils.IsWindows())
        {
            return new(false, -1, string.Empty, "SlipNet scanner is unavailable on this platform.");
        }

        var runtime = GetRuntimePath();
        if (!File.Exists(runtime))
        {
            return new(false, -1, string.Empty, "SlipNet runtime is missing.");
        }

        var tempRoot = Path.Combine(Path.GetTempPath(), $"v2app-slipnet-scan-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        var buffer = new StringBuilder();
        Process? scanner = null;
        try
        {
            var outputPath = options.OutputPath.TrimEx().NullIfEmpty() ?? Path.Combine(tempRoot, "results.txt");
            string? resolverPath = null;

            if (options.ResolverIp.IsNullOrEmpty())
            {
                if (options.ResolverFile.IsNotEmpty())
                {
                    resolverPath = options.ResolverFile!.TrimEx();
                    if (!File.Exists(resolverPath))
                    {
                        return new(false, -1, string.Empty, "The custom resolver file does not exist.");
                    }
                }
                else if (options.ResolverIps.IsNotEmpty())
                {
                    var ips = ParseResolverIps(options.ResolverIps);
                    if (ips.Count == 0)
                    {
                        return new(false, -1, string.Empty, "The custom resolver list contains no valid IP addresses.");
                    }
                    resolverPath = Path.Combine(tempRoot, "custom-resolvers.txt");
                    await File.WriteAllLinesAsync(resolverPath, ips, cancellationToken);
                }
                else
                {
                    resolverPath = GetBundledResolversPath(runtime);
                    if (!File.Exists(resolverPath))
                    {
                        return new(false, -1, string.Empty, "The bundled SlipNet resolver repository is missing.");
                    }
                }
            }

            var psi = CreateScanStartInfo(runtime, node, options, resolverPath, outputPath);
            scanner = new Process { StartInfo = psi, EnableRaisingEvents = true };
            DataReceivedEventHandler handler = (_, eventArgs) =>
            {
                if (eventArgs.Data.IsNullOrEmpty())
                {
                    return;
                }

                var safe = SanitizeOutput(eventArgs.Data, node.Address);
                lock (buffer)
                {
                    buffer.AppendLine(safe);
                }
                if (onOutput is not null)
                {
                    _ = onOutput(safe);
                }
            };
            scanner.OutputDataReceived += handler;
            scanner.ErrorDataReceived += handler;

            lock (_scannerLock)
            {
                if (_scannerProcess is { HasExited: false })
                {
                    scanner.Dispose();
                    return new(false, -1, string.Empty, "SlipNet scanner is already running.");
                }
                _scannerProcess = scanner;
            }

            if (!scanner.Start())
            {
                return new(false, -1, string.Empty, "SlipNet scanner did not start.");
            }
            if (_ownerJob is not null && !_ownerJob.AddProcess(scanner.Handle))
            {
                scanner.Kill(true);
                return new(false, -1, string.Empty, "SlipNet scanner could not be attached to the app lifetime.");
            }
            scanner.BeginOutputReadLine();
            scanner.BeginErrorReadLine();

            await scanner.WaitForExitAsync(cancellationToken);
            var exitCode = scanner.ExitCode;

            if (File.Exists(outputPath))
            {
                var raw = await File.ReadAllTextAsync(outputPath, cancellationToken);
                var safe = SanitizeOutput(raw, node.Address);
                if (safe.IsNotEmpty())
                {
                    lock (buffer)
                    {
                        if (buffer.Length > 0)
                        {
                            buffer.AppendLine();
                        }
                        buffer.Append(safe);
                    }
                }
            }

            var output = buffer.ToString();
            return new(exitCode == 0, exitCode, output, exitCode == 0 ? "SlipNet scan completed." : "SlipNet scan failed.");
        }
        catch (OperationCanceledException)
        {
            await StopScannerProcessAsync(scanner);
            return new(false, -1, buffer.ToString(), "SlipNet scan cancelled.");
        }
        catch (Exception ex)
        {
            await StopScannerProcessAsync(scanner);
            return new(false, -1, buffer.ToString(), $"SlipNet scanner failed ({ex.GetType().Name}).");
        }
        finally
        {
            lock (_scannerLock)
            {
                if (ReferenceEquals(_scannerProcess, scanner))
                {
                    _scannerProcess = null;
                }
            }
            scanner?.Dispose();
            try
            {
                Directory.Delete(tempRoot, true);
            }
            catch
            {
            }
        }
    }

    public async Task CancelScanAsync()
    {
        Process? scanner;
        lock (_scannerLock)
        {
            scanner = _scannerProcess;
        }
        await StopScannerProcessAsync(scanner);
    }

    internal static ProfileItem CreateBridgeProfile(ProfileItem source, int localPort)
        => CreateBridgeProfile(source, Global.Loopback, localPort);

    internal static ProfileItem CreateBridgeProfile(ProfileItem source, string bridgeHost, int localPort)
    {
        return new ProfileItem
        {
            IndexId = source.IndexId,
            Subid = source.Subid,
            IsSub = source.IsSub,
            Remarks = SlipNetFmt.GetDisplayName(source.Address, source.Remarks),
            CoreType = ECoreType.Xray,
            ConfigType = EConfigType.SOCKS,
            Address = bridgeHost,
            Port = localPort,
            Network = string.Empty,
            StreamSecurity = string.Empty
        };
    }

    internal static CoreConfigContext CreateBridgeContext(CoreConfigContext source, int localPort)
        => CreateBridgeContext(source, Global.Loopback, localPort);

    internal static CoreConfigContext CreateBridgeContext(CoreConfigContext source, string bridgeHost, int localPort)
    {
        var bridge = CreateBridgeProfile(source.Node, bridgeHost, localPort);
        var proxies = new Dictionary<string, ProfileItem>(source.AllProxiesMap, StringComparer.Ordinal);
        foreach (var key in proxies
                     .Where(pair => pair.Value.IndexId == source.Node.IndexId)
                     .Select(pair => pair.Key)
                     .ToList())
        {
            proxies[key] = bridge;
        }
        proxies[bridge.IndexId] = bridge;
        if (bridge.Remarks.IsNotEmpty())
        {
            proxies[$"remark:{bridge.Remarks}"] = bridge;
        }

        return source with
        {
            Node = bridge,
            RunCoreType = ECoreType.Xray,
            AllProxiesMap = proxies
        };
    }

    internal static ProcessStartInfo CreateConnectStartInfo(string runtime, ProfileItem node, int localPort)
        => CreateConnectStartInfo(runtime, node, Global.Loopback, localPort);

    internal static ProcessStartInfo CreateConnectStartInfo(string runtime, ProfileItem node, string listenHost, int localPort)
    {
        var psi = CreateBaseStartInfo(runtime);
        foreach (var arg in BuildConnectArguments(node, listenHost, localPort))
        {
            psi.ArgumentList.Add(arg);
        }
        return psi;
    }

    internal static IReadOnlyList<string> BuildConnectArguments(ProfileItem node, string listenHost, int localPort)
    {
        var args = new List<string>
        {
            "--host", NormalizeListenHost(listenHost),
            "--port", localPort.ToString()
        };

        var extra = node.GetProtocolExtra();
        AddOption(args, "--dns", extra.SlipNetDns);
        if (extra.SlipNetDirect == true)
        {
            args.Add("--direct");
        }
        AddOption(args, "--utls", extra.SlipNetUtls);
        AddOption(args, "--max-query-size", extra.SlipNetMaxQuerySize);
        AddOption(args, "--max-qname-len", extra.SlipNetMaxQnameLen);
        AddOption(args, "--resolver-mode", extra.SlipNetResolverMode);
        AddOption(args, "--spread-count", extra.SlipNetSpreadCount);
        AddOption(args, "--vaydns-record-type", extra.SlipNetVayRecordType);
        AddOptionAllowZero(args, "--vaydns-rps", extra.SlipNetVayRps);
        if (extra.SlipNetVayDnsttCompat == true)
        {
            args.Add("--vaydns-dnstt-compat");
        }
        AddOption(args, "--vaydns-idle-timeout", extra.SlipNetVayIdleTimeout);
        AddOption(args, "--vaydns-keepalive", extra.SlipNetVayKeepalive);
        AddOption(args, "--vaydns-udp-timeout", extra.SlipNetVayUdpTimeout);
        AddOptionAllowZero(args, "--vaydns-max-labels", extra.SlipNetVayMaxLabels);
        AddOption(args, "--vaydns-client-id-size", extra.SlipNetVayClientIdSize);
        args.Add(node.Address);
        return args;
    }

    internal static ProcessStartInfo CreateScanStartInfo(
        string runtime,
        ProfileItem node,
        SlipNetScanOptions options,
        string? resolverPath,
        string outputPath)
    {
        var psi = CreateBaseStartInfo(runtime);
        foreach (var arg in BuildScanArguments(node, options, resolverPath, outputPath))
        {
            psi.ArgumentList.Add(arg);
        }
        return psi;
    }

    internal static IReadOnlyList<string> BuildScanArguments(
        ProfileItem node,
        SlipNetScanOptions options,
        string? resolverPath,
        string outputPath)
    {
        var args = new List<string> { "scan" };
        if (options.UseConfig)
        {
            args.Add("--config");
            args.Add(node.Address);
        }
        else
        {
            args.Add("--domain");
            args.Add(options.Domain!.TrimEx());
        }

        if (options.ResolverIp.IsNotEmpty())
        {
            args.Add("--ip");
            args.Add(options.ResolverIp!.TrimEx());
        }
        else
        {
            if (resolverPath.IsNullOrEmpty())
            {
                throw new InvalidOperationException("A resolver file is required when --ip is not used.");
            }
            args.Add("--ips");
            args.Add(resolverPath!);
        }

        AddOption(args, "--timeout", options.TimeoutMs);
        AddOption(args, "--concurrency", options.Concurrency);
        AddOption(args, "--port", options.DnsPort);
        if (options.E2E)
        {
            args.Add("--e2e");
        }
        if (options.E2EOnly)
        {
            args.Add("--e2e-only");
        }
        AddOption(args, "--pubkey", options.PublicKey);
        if (options.NoizDns)
        {
            args.Add("--noizdns");
        }
        if (options.VayDns)
        {
            args.Add("--vaydns");
        }
        AddOption(args, "--e2e-concurrency", options.E2EConcurrency);
        AddOption(args, "--e2e-timeout", options.E2ETimeoutMs);
        AddOption(args, "--e2e-url", options.E2EUrl);
        AddOptionAllowZero(args, "--e2e-threshold", options.E2EThreshold);
        if (options.Verify)
        {
            args.Add("--verify");
        }
        AddOption(args, "--prism-timeout", options.PrismTimeoutMs);
        AddOption(args, "--probes", options.Probes);
        AddOption(args, "--threshold", options.Threshold);
        AddOptionAllowZero(args, "--response-size", options.ResponseSize);
        if (options.Prefilter)
        {
            args.Add("--prefilter");
        }
        AddOption(args, "--max-query-size", options.MaxQuerySize);
        args.Add("--output");
        args.Add(outputPath);
        return args;
    }

    internal static string BuildConnectCommandPreview(ProfileItem node)
    {
        var extra = node.GetProtocolExtra();
        var host = NormalizeListenHost(extra.SlipNetHost);
        var hasExplicitPort = extra.SlipNetPort is > 0 and < 65536;
        var port = hasExplicitPort ? extra.SlipNetPort!.Value : PreferredPort;
        var args = BuildConnectArguments(node, host, port).ToList();
        if (!hasExplicitPort)
        {
            var index = args.IndexOf("--port");
            if (index >= 0 && index + 1 < args.Count)
            {
                args[index + 1] = "<auto-free-port>";
            }
        }
        return FormatCommandPreview(args, node.Address);
    }

    internal static string BuildScanCommandPreview(ProfileItem node, SlipNetScanOptions options)
    {
        string? resolverPath;
        if (options.ResolverIp.IsNotEmpty())
        {
            resolverPath = null;
        }
        else if (options.ResolverFile.IsNotEmpty())
        {
            resolverPath = options.ResolverFile!.TrimEx();
        }
        else if (options.ResolverIps.IsNotEmpty())
        {
            resolverPath = "<temporary-resolver-list>";
        }
        else
        {
            resolverPath = "<bundled-resolvers.txt>";
        }

        var outputPath = options.OutputPath.TrimEx().NullIfEmpty() ?? "<temporary-results-file>";
        var args = BuildScanArguments(node, options, resolverPath, outputPath);
        return FormatCommandPreview(args, node.Address);
    }

    internal static string GetBundledResolversPath(string runtime)
        => Path.Combine(Path.GetDirectoryName(runtime) ?? Utils.StartupPath(), "resolvers.txt");

    internal static IReadOnlyList<string> ParseResolverIps(string? value)
    {
        if (value.IsNullOrEmpty())
        {
            return [];
        }

        return value!
            .Split(['\r', '\n', ',', ';', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(candidate => IPAddress.TryParse(candidate, out _))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    internal static string NormalizeListenHost(string? host)
        => host.TrimEx().NullIfEmpty() ?? Global.Loopback;

    internal static string ResolveBridgeHost(string listenHost)
    {
        var normalized = NormalizeListenHost(listenHost);
        return normalized.Equals("0.0.0.0", StringComparison.OrdinalIgnoreCase)
               || normalized.Equals("::", StringComparison.OrdinalIgnoreCase)
               || normalized.Equals("[::]", StringComparison.OrdinalIgnoreCase)
               || normalized.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            ? Global.Loopback
            : normalized;
    }

    private static string FormatCommandPreview(IEnumerable<string> args, string canonicalUri)
    {
        var command = "slipnet " + string.Join(" ", args.Select(QuoteArgument));
        return SanitizeOutput(command, canonicalUri);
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
        return $"\"{value.Replace("\"", "\\\"")}\"";
    }

    internal static string SanitizeOutput(string? value, string? canonicalUri = null)
    {
        if (value.IsNullOrEmpty())
        {
            return string.Empty;
        }

        var safe = value!;
        if (canonicalUri.IsNotEmpty())
        {
            safe = safe.Replace(canonicalUri!, "[slipnet-config-redacted]", StringComparison.Ordinal);
        }
        safe = Regex.Replace(safe, @"slipnet(?:-enc)?://[^\s\r\n]+", "[slipnet-config-redacted]", RegexOptions.IgnoreCase);
        safe = Regex.Replace(safe, @"(?i)(password|passwd|token|secret|private[_-]?key|ssh[_-]?key)\s*[:=]\s*[^\s,;]+", "$1=[redacted]");
        safe = Regex.Replace(safe, @"://[^\s/@:]+:[^\s/@]+@", "://[credentials-redacted]@");
        return safe;
    }

    internal static Task<bool> WaitForSocksReadyAsync(
        int port,
        TimeSpan timeout,
        Func<bool>? processAlive = null,
        CancellationToken cancellationToken = default)
        => WaitForSocksReadyAsync(Global.Loopback, port, timeout, processAlive, cancellationToken);

    internal static async Task<bool> WaitForSocksReadyAsync(
        string host,
        int port,
        TimeSpan timeout,
        Func<bool>? processAlive = null,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts = new CancellationTokenSource(timeout);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(timeoutCts.Token, cancellationToken);
        var token = linkedCts.Token;
        ReadOnlyMemory<byte> greeting = new byte[] { 0x05, 0x01, 0x00 };

        while (!token.IsCancellationRequested)
        {
            if (processAlive is not null && !processAlive())
            {
                return false;
            }

            using var tcp = new TcpClient();
            using var attemptCts = new CancellationTokenSource(SocksProbeAttemptTimeout);
            using var attemptLinked = CancellationTokenSource.CreateLinkedTokenSource(token, attemptCts.Token);
            try
            {
                await tcp.ConnectAsync(host, port, attemptLinked.Token);
                var stream = tcp.GetStream();
                await stream.WriteAsync(greeting, attemptLinked.Token);
                var response = new byte[2];
                var read = await stream.ReadAsync(response, attemptLinked.Token);
                if (read == 2 && response[0] == 0x05 && response[1] != 0xFF)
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
            WorkingDirectory = Path.GetDirectoryName(runtime) ?? Utils.StartupPath(),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
    }

    private static Process CreateProcess(
        ProcessStartInfo startInfo,
        string canonicalUri,
        Func<bool, string, Task>? updateFunc)
    {
        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        DataReceivedEventHandler handler = (_, eventArgs) =>
        {
            if (eventArgs.Data.IsNullOrEmpty() || updateFunc is null)
            {
                return;
            }
            _ = updateFunc(false, SanitizeOutput(eventArgs.Data, canonicalUri) + Environment.NewLine);
        };
        process.OutputDataReceived += handler;
        process.ErrorDataReceived += handler;
        return process;
    }

    private static void AddOption(List<string> args, string name, string? value)
    {
        if (value.IsNullOrEmpty())
        {
            return;
        }
        args.Add(name);
        args.Add(value!.TrimEx());
    }

    private static void AddOption(List<string> args, string name, int? value)
    {
        if (value is not > 0)
        {
            return;
        }
        args.Add(name);
        args.Add(value.Value.ToString());
    }

    private static void AddOptionAllowZero(List<string> args, string name, int? value)
    {
        if (value is null or < 0)
        {
            return;
        }
        args.Add(name);
        args.Add(value.Value.ToString());
    }

    private static string GetRuntimePath()
    {
        return Utils.GetBinPath("slipnet.exe", "slipnet");
    }

    private async Task EmitStageAsync(string stage)
    {
        Logging.SaveLog($"SlipNet stage={stage}");
        if (_updateFunc is not null)
        {
            await _updateFunc(false, $"SlipNet stage={stage}{Environment.NewLine}");
        }
    }

    private async Task StopProcessOnlyAsync()
    {
        var process = _process;
        _process = null;
        if (process is null)
        {
            return;
        }

        try
        {
            if (!process.HasExited)
            {
                process.Kill(true);
                await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(2));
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
        if (scanner is null)
        {
            return;
        }

        try
        {
            if (!scanner.HasExited)
            {
                scanner.Kill(true);
                await scanner.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(2));
            }
        }
        catch
        {
        }
    }
}
