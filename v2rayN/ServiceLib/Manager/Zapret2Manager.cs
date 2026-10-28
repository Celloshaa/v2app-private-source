namespace ServiceLib.Manager;

public sealed class Zapret2Manager
{
    private const string RequestFileName = "zapret2-helper-request.json";
    private const string StateFileName = "zapret2-helper-state.json";
    private static readonly Lazy<Zapret2Manager> _instance = new(() => new());

    public static Zapret2Manager Instance => _instance.Value;

    private Zapret2Manager()
    {
    }

    public Task<(bool Success, string Message)> StartForNodeAsync(ProfileItem node)
    {
        return StartForNodeAsync(node, null);
    }

    public async Task<(bool Success, string Message)> StartForNodeAsync(ProfileItem node, string? profileIdOverride)
    {
        var profileId = profileIdOverride.IsNullOrEmpty()
            ? BypassProfileManager.Instance.GetEffectiveProfileId(node)
            : profileIdOverride!;
        return await StartForNodesAsync([node], profileId);
    }

    public async Task<(bool Success, string Message)> StartForNodesAsync(
        IReadOnlyList<ProfileItem> nodes,
        string profileId)
    {
        if (nodes.Count == 0)
        {
            return (false, "Zapret2 batch requires at least one configuration.");
        }

        if (profileId == BypassProfileManager.DirectProfileId)
        {
            var cleanup = await CleanupStaleIfPresentAsync();
            return cleanup.Success
                ? (true, "Bypass: Direct")
                : cleanup;
        }

        var incompatible = nodes.FirstOrDefault(node => !BypassProfileManager.IsCompatible(node, profileId));
        if (incompatible is not null)
        {
            return (false, $"Selected bypass profile is not compatible with '{incompatible.Remarks}'.");
        }

        if (!Utils.IsWindows())
        {
            return (false, "Zapret2 packet bypass is only available on Windows in this build.");
        }

        if (!Zapret2ProfileManager.Instance.TryGetProfile(profileId, out var profile))
        {
            return (false, "Selected Zapret2 profile no longer exists.");
        }

        var validation = Zapret2ProfileManager.Instance.Validate(profile);
        if (!validation.Success)
        {
            return (false, $"Selected Zapret2 profile is invalid: {validation.Message}");
        }

        var runtimePath = GetRuntimePath();
        var helperPath = GetHelperPath();
        var required = new[]
        {
            helperPath,
            Path.Combine(runtimePath, "winws2.exe"),
            Path.Combine(runtimePath, "cygwin1.dll"),
            Path.Combine(runtimePath, "WinDivert.dll"),
            Path.Combine(runtimePath, "WinDivert64.sys"),
            Path.Combine(runtimePath, "lua", "zapret-lib.lua"),
            Path.Combine(runtimePath, "lua", "zapret-antidpi.lua")
        };

        var missing = required.FirstOrDefault(path => !File.Exists(path));
        if (missing is not null)
        {
            return (false, $"Bundled Zapret2 runtime is incomplete: {Path.GetFileName(missing)} is missing.");
        }

        var ports = nodes
            .Select(node => profile.PortMode == "fixed" ? profile.FixedPort : node.Port)
            .Distinct()
            .ToList();
        if (ports.Count != 1)
        {
            return (false, "Zapret2 batch requires configurations with the same effective destination port.");
        }
        var port = ports[0];

        var targetIPv4 = new HashSet<string>(StringComparer.Ordinal);
        var targetIPv6 = new HashSet<string>(StringComparer.Ordinal);
        if (profile.DestinationScope == "node")
        {
            foreach (var node in nodes)
            {
                var resolved = await ResolveTargetAddressesAsync(node.Address, profile.AddressFamily);
                if (resolved.IPv4.Count == 0 && resolved.IPv6.Count == 0)
                {
                    return (false, $"Zapret2 could not resolve a {profile.AddressFamily} destination for '{node.Remarks}'.");
                }
                targetIPv4.UnionWith(resolved.IPv4);
                targetIPv6.UnionWith(resolved.IPv6);
            }
        }

        var interfaceIndex = ResolveInterfaceIndex(profile);
        if (!profile.InterfaceName.IsNullOrEmpty() && interfaceIndex is null)
        {
            return (false, $"Network interface '{profile.InterfaceName}' is not available.");
        }

        using var ownerProcess = Process.GetCurrentProcess();
        var request = new HelperRequest
        {
            RuntimePath = runtimePath,
            StatePath = GetStatePath(),
            OwnerPid = Environment.ProcessId,
            OwnerStartTimeUtcTicks = ownerProcess.StartTime.ToUniversalTime().Ticks,
            StrategyId = profileId,
            TargetIPv4 = [.. targetIPv4],
            TargetIPv6 = [.. targetIPv6],
            Port = port,
            Payload = profile.Payload,
            L7 = profile.L7,
            Positions = profile.Positions,
            Repeats = profile.Repeats,
            IpId = profile.IpId,
            DestinationScope = profile.DestinationScope,
            InterfaceIndex = interfaceIndex
        };

        var requestPath = GetRequestPath();
        File.WriteAllText(requestPath, JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true }));

        Logging.SaveLog($"Zapret2 start profile={profileId} scope={profile.DestinationScope} family={profile.AddressFamily} port={port} nodes={nodes.Count} targets4={targetIPv4.Count} targets6={targetIPv6.Count}");
        var result = await RunHelperAsync("start", requestPath);
        if (!result.Success)
        {
            return result;
        }

        if (!TryReadOwnedState(out var state) || state?.Pid is null)
        {
            await RunHelperAsync("cleanup", requestPath);
            return (false, "Zapret2 helper started but readiness state was not produced.");
        }

        try
        {
            using var process = Process.GetProcessById(state.Pid.Value);
            if (process.HasExited)
            {
                await RunHelperAsync("cleanup", requestPath);
                return (false, "Zapret2 helper exited during readiness verification.");
            }
        }
        catch (Exception ex)
        {
            await RunHelperAsync("cleanup", requestPath);
            Logging.SaveLog("Zapret2 readiness verification", ex);
            return (false, "Zapret2 readiness verification failed.");
        }

        return (true, nodes.Count == 1 ? $"Bypass: {profile.Name}" : $"Bypass batch: {profile.Name} · {nodes.Count} configurations");
    }

    public async Task<(bool Success, string Message)> StopAsync()
    {
        if (!File.Exists(GetStatePath()))
        {
            return (true, "Zapret2 inactive");
        }

        var request = BuildCleanupRequest();
        var requestPath = GetRequestPath();
        File.WriteAllText(requestPath, JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true }));

        var result = await RunHelperAsync("stop", requestPath);
        if (!result.Success)
        {
            return result;
        }

        return File.Exists(GetStatePath())
            ? (false, "Zapret2 cleanup did not remove its state file.")
            : (true, "Zapret2 stopped");
    }

    public async Task<(bool Success, string Message)> CleanupStaleIfPresentAsync()
    {
        if (!File.Exists(GetStatePath()))
        {
            return (true, "No stale Zapret2 state");
        }

        var request = BuildCleanupRequest();
        var requestPath = GetRequestPath();
        File.WriteAllText(requestPath, JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true }));
        return await RunHelperAsync("cleanup", requestPath);
    }

    internal static async Task<bool> ActiveFilterMayCaptureAsync(ProfileItem node)
    {
        if (!TryReadOwnedState(out var state) || state?.Pid is null)
        {
            return false;
        }

        try
        {
            using var process = Process.GetProcessById(state.Pid.Value);
            if (process.HasExited)
            {
                return false;
            }
        }
        catch
        {
            return false;
        }

        if (state.Port != node.Port)
        {
            return false;
        }

        if (string.Equals(state.DestinationScope, "all", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var resolved = await ResolveTargetAddressesAsync(node.Address, "dual");
        return resolved.IPv4.Any(ip => state.TargetIPv4.Contains(ip, StringComparer.Ordinal))
            || resolved.IPv6.Any(ip => state.TargetIPv6.Contains(ip, StringComparer.Ordinal));
    }

    internal static async Task<bool> ActiveBroadFilterWouldContaminateAsync(ProfileItem node)
    {
        if (!TryReadOwnedState(out var state) || state?.Pid is null || state.SourcePorts.Count > 0)
        {
            return false;
        }
        try
        {
            using var process = Process.GetProcessById(state.Pid.Value);
            if (process.HasExited)
            {
                return false;
            }
        }
        catch
        {
            return false;
        }
        if (state.Port != node.Port)
        {
            return false;
        }
        if (string.Equals(state.DestinationScope, "all", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        var resolved = await ResolveTargetAddressesAsync(node.Address, "dual");
        return resolved.IPv4.Any(ip => state.TargetIPv4.Contains(ip, StringComparer.Ordinal))
            || resolved.IPv6.Any(ip => state.TargetIPv6.Contains(ip, StringComparer.Ordinal));
    }

    internal async Task<(Zapret2TestSessionHandle? Session, string Message)> StartOptimizationSessionAsync(
        ProfileItem node,
        Zapret2OptimizationStrategy strategy,
        IPAddress remoteAddress,
        IReadOnlyCollection<int> sourcePorts,
        CancellationToken cancellationToken = default)
    {
        var prepared = PrepareOptimizationSession(node, strategy, remoteAddress, sourcePorts);
        if (prepared.Pending is null)
        {
            return (null, prepared.Message);
        }

        var batch = await StartOptimizationSessionsAsync([prepared.Pending], cancellationToken);
        return batch.Sessions.Count == 1
            ? (batch.Sessions[0], batch.Message)
            : (null, batch.Message);
    }

    internal (Zapret2PendingTestSession? Pending, string Message) PrepareOptimizationSession(
        ProfileItem node,
        Zapret2OptimizationStrategy strategy,
        IPAddress remoteAddress,
        IReadOnlyCollection<int> sourcePorts)
    {
        if (!Utils.IsWindows())
        {
            return (null, "Zapret2 W2 test sessions are only available on Windows.");
        }
        if (!BypassProfileManager.IsPhase1ZapretEligibleNode(node))
        {
            return (null, "Configuration is not eligible for the Zapret2 TLS optimizer.");
        }
        if (sourcePorts.Count == 0 || sourcePorts.Any(port => port is <= 0 or >= 65536))
        {
            return (null, "W2 test session requires valid owned source ports.");
        }

        ArgumentNullException.ThrowIfNull(remoteAddress);
        if (remoteAddress.AddressFamily is not (AddressFamily.InterNetwork or AddressFamily.InterNetworkV6))
        {
            return (null, "W2 requires an IPv4 or IPv6 remote endpoint.");
        }

        var runtimePath = GetOptimizationRuntimePath();
        var helperPath = GetHelperPath();
        var required = new[]
        {
            helperPath,
            Path.Combine(runtimePath, "winws2.exe"),
            Path.Combine(runtimePath, "cygwin1.dll"),
            Path.Combine(runtimePath, "WinDivert.dll"),
            Path.Combine(runtimePath, "WinDivert64.sys"),
            Path.Combine(runtimePath, "lua", "zapret-lib.lua"),
            Path.Combine(runtimePath, "lua", "zapret-antidpi.lua")
        };
        var missing = required.FirstOrDefault(path => !File.Exists(path));
        if (missing is not null)
        {
            return (null, $"Bundled Zapret2 runtime is incomplete: {Path.GetFileName(missing)} is missing.");
        }

        var sessionId = Guid.NewGuid().ToString("N");
        var requestPath = Utils.GetConfigPath($"zapret2-w2-{sessionId}-request.json");
        var statePath = Utils.GetConfigPath($"zapret2-w2-{sessionId}-state.json");
        using var ownerProcess = Process.GetCurrentProcess();
        var request = new HelperRequest
        {
            RuntimePath = runtimePath,
            StatePath = statePath,
            OwnerPid = Environment.ProcessId,
            OwnerStartTimeUtcTicks = ownerProcess.StartTime.ToUniversalTime().Ticks,
            StrategyId = strategy.Id,
            TargetIPv4 = remoteAddress.AddressFamily == AddressFamily.InterNetwork ? [remoteAddress.ToString()] : [],
            TargetIPv6 = remoteAddress.AddressFamily == AddressFamily.InterNetworkV6 ? [remoteAddress.ToString()] : [],
            Port = node.Port,
            Payload = strategy.Payload,
            L7 = strategy.L7,
            Positions = "0,1",
            Repeats = 1,
            IpId = "rnd",
            DestinationScope = "node",
            SourcePorts = sourcePorts.Distinct().Order().ToList(),
            LuaDesync = [.. strategy.LuaDesync],
            TestSession = true
        };
        File.WriteAllText(requestPath, JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true }));
        return (new Zapret2PendingTestSession(sessionId, requestPath, statePath, strategy.Id, strategy.Name, [.. request.SourcePorts]),
            $"Prepared W2 session: {strategy.Name}");
    }

    internal async Task<(IReadOnlyList<Zapret2TestSessionHandle> Sessions, string Message)> StartOptimizationSessionsAsync(
        IReadOnlyList<Zapret2PendingTestSession> pending,
        CancellationToken cancellationToken = default)
    {
        if (pending.Count == 0)
        {
            return ([], "No W2 sessions were prepared.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var batchPath = Utils.GetConfigPath($"zapret2-w2-batch-{Guid.NewGuid():N}.json");
        File.WriteAllText(batchPath, JsonSerializer.Serialize(
            new HelperBatch { RequestPaths = pending.Select(x => x.RequestPath).ToList() },
            new JsonSerializerOptions { WriteIndented = true }));

        try
        {
            var result = await RunHelperAsync("start-batch", batchPath);
            if (!result.Success)
            {
                foreach (var item in pending)
                {
                    TryDelete(item.RequestPath);
                    TryDelete(item.StatePath);
                }
                return ([], result.Message);
            }

            var sessions = new List<Zapret2TestSessionHandle>(pending.Count);
            foreach (var item in pending)
            {
                if (!TryReadState(item.StatePath, out var state) || state?.Pid is null)
                {
                    foreach (var started in sessions)
                    {
                        await StopOptimizationSessionAsync(started);
                    }
                    return ([], $"W2 batch readiness state missing for {item.StrategyName}.");
                }
                sessions.Add(new(item.SessionId, item.RequestPath, item.StatePath, state.Pid.Value, item.StrategyId, item.SourcePorts));
            }

            return (sessions, $"W2 batch ready: {sessions.Count} isolated Zapret2 sessions from one elevation.");
        }
        finally
        {
            TryDelete(batchPath);
        }
    }

    internal async Task<(bool Success, string Message)> StopOptimizationSessionsAsync(
        IReadOnlyList<Zapret2TestSessionHandle> sessions)
    {
        if (sessions.Count == 0)
        {
            return (true, "No W2 sessions to stop.");
        }

        var batchPath = Utils.GetConfigPath($"zapret2-w2-stop-{Guid.NewGuid():N}.json");
        File.WriteAllText(batchPath, JsonSerializer.Serialize(
            new HelperBatch { RequestPaths = sessions.Select(x => x.RequestPath).ToList() },
            new JsonSerializerOptions { WriteIndented = true }));
        try
        {
            var result = await RunHelperAsync("stop-batch", batchPath);
            foreach (var session in sessions)
            {
                TryDelete(session.RequestPath);
                TryDelete(session.StatePath);
            }
            return result.Success
                ? (true, $"Stopped {sessions.Count} isolated W2 sessions from one elevation.")
                : result;
        }
        finally
        {
            TryDelete(batchPath);
        }
    }

    internal async Task<(bool Success, string Message)> StopOptimizationSessionAsync(Zapret2TestSessionHandle session)
    {
        if (!File.Exists(session.RequestPath))
        {
            TryDelete(session.StatePath);
            return (true, "W2 session already stopped.");
        }

        var result = await RunHelperAsync("stop", session.RequestPath);
        TryDelete(session.RequestPath);
        TryDelete(session.StatePath);
        return result.Success
            ? (true, "W2 session stopped without sweeping other Zapret2 processes.")
            : result;
    }

    public static IReadOnlyList<string> GetExactStrategyArguments(string profileId)
    {
        return Zapret2ProfileManager.GetBuiltInProfiles().FirstOrDefault(x => x.Id == profileId) is { } profile
            ? BuildStrategyArguments(profile)
            : [];
    }

    public static IReadOnlyList<string> BuildStrategyArguments(Zapret2ProfileDefinition profile)
    {
        return
        [
            $"--payload={profile.Payload}",
            $"--lua-desync=tcpseg:pos={profile.Positions}:ip_id={profile.IpId}:repeats={profile.Repeats}"
        ];
    }

    public static string BuildRawFilter(IEnumerable<string> ipv4, int port)
    {
        return BuildRawFilter(ipv4, [], port, "node", null, []);
    }

    public static string BuildRawFilter(
        IEnumerable<string> ipv4,
        IEnumerable<string> ipv6,
        int port,
        string destinationScope,
        int? interfaceIndex)
    {
        return BuildRawFilter(ipv4, ipv6, port, destinationScope, interfaceIndex, []);
    }

    public static string BuildRawFilter(
        IEnumerable<string> ipv4,
        IEnumerable<string> ipv6,
        int port,
        string destinationScope,
        int? interfaceIndex,
        IEnumerable<int> sourcePorts)
    {
        var v4 = ipv4.Distinct(StringComparer.Ordinal).ToList();
        var v6 = ipv6.Distinct(StringComparer.Ordinal).ToList();
        var ports = sourcePorts.Distinct().Order().ToList();
        if (ports.Any(value => value is <= 0 or >= 65536))
        {
            throw new ArgumentOutOfRangeException(nameof(sourcePorts), "Source ports must be in the TCP port range.");
        }

        var interfaceExpr = interfaceIndex is null ? string.Empty : $"&&ifIdx=={interfaceIndex.Value}";
        var outPortExpr = ports.Count == 0
            ? string.Empty
            : $"&&({string.Join("||", ports.Select(value => $"tcp.SrcPort=={value}"))})";
        var inPortExpr = ports.Count == 0
            ? string.Empty
            : $"&&({string.Join("||", ports.Select(value => $"tcp.DstPort=={value}"))})";

        if (destinationScope == "all")
        {
            return $"--wf-raw=(outbound&&tcp.DstPort=={port}{outPortExpr}{interfaceExpr})||(inbound&&tcp.SrcPort=={port}{inPortExpr}{interfaceExpr})";
        }

        var outTerms = new List<string>();
        var inTerms = new List<string>();
        outTerms.AddRange(v4.Select(ip => $"ip.DstAddr=={ip}"));
        inTerms.AddRange(v4.Select(ip => $"ip.SrcAddr=={ip}"));
        outTerms.AddRange(v6.Select(ip => $"ipv6.DstAddr=={ip}"));
        inTerms.AddRange(v6.Select(ip => $"ipv6.SrcAddr=={ip}"));
        if (outTerms.Count == 0)
        {
            throw new ArgumentException("Node-scoped Zapret2 filter requires at least one destination address.", nameof(ipv4));
        }

        var outExpr = string.Join("||", outTerms);
        var inExpr = string.Join("||", inTerms);
        return $"--wf-raw=(outbound&&tcp.DstPort=={port}{outPortExpr}&&({outExpr}){interfaceExpr})||(inbound&&tcp.SrcPort=={port}{inPortExpr}&&({inExpr}){interfaceExpr})";
    }

    private static async Task<(List<string> IPv4, List<string> IPv6)> ResolveTargetAddressesAsync(
        string address,
        string addressFamily)
    {
        var addresses = new List<IPAddress>();
        if (IPAddress.TryParse(address, out var parsed))
        {
            addresses.Add(parsed);
        }
        else
        {
            try
            {
                addresses.AddRange(await Dns.GetHostAddressesAsync(address));
            }
            catch (Exception ex)
            {
                Logging.SaveLog("Zapret2 DNS resolve", ex);
                return ([], []);
            }
        }

        var ipv4 = addressFamily is "ipv4" or "dual"
            ? addresses.Where(ip => ip.AddressFamily == AddressFamily.InterNetwork)
                .Select(ip => ip.ToString())
                .Distinct(StringComparer.Ordinal)
                .ToList()
            : [];

        var ipv6 = addressFamily is "ipv6" or "dual"
            ? addresses.Where(ip => ip.AddressFamily == AddressFamily.InterNetworkV6)
                .Select(ip => ip.ToString())
                .Distinct(StringComparer.Ordinal)
                .ToList()
            : [];

        return (ipv4, ipv6);
    }

    private static int? ResolveInterfaceIndex(Zapret2ProfileDefinition profile)
    {
        if (profile.InterfaceName.IsNullOrEmpty())
        {
            return null;
        }

        var network = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(x =>
                string.Equals(x.Name, profile.InterfaceName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(x.Id, profile.InterfaceName, StringComparison.OrdinalIgnoreCase));

        if (network is null)
        {
            return null;
        }

        var properties = network.GetIPProperties();
        return profile.AddressFamily == "ipv6"
            ? properties.GetIPv6Properties()?.Index
            : properties.GetIPv4Properties()?.Index ?? properties.GetIPv6Properties()?.Index;
    }

    private static HelperRequest BuildCleanupRequest()
    {
        return new HelperRequest
        {
            RuntimePath = GetRuntimePath(),
            StatePath = GetStatePath(),
            StrategyId = BypassProfileManager.ZapretTlsGenericProfileId,
            TargetIPv4 = ["127.0.0.1"],
            Port = 443,
            Payload = "tls_client_hello",
            L7 = "tls",
            Positions = "0,midsld",
            Repeats = 260,
            IpId = "rnd",
            DestinationScope = "node"
        };
    }

    private static async Task<(bool Success, string Message)> RunHelperAsync(string command, string requestPath)
    {
        var helperPath = GetHelperPath();
        if (!File.Exists(helperPath))
        {
            return (false, "Bundled Zapret2 helper is missing.");
        }

        var diagnosticPath = requestPath + ".error.txt";
        TryDelete(diagnosticPath);
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = helperPath,
                Arguments = $"{command} \"{requestPath}\"",
                WorkingDirectory = Path.GetDirectoryName(helperPath)!,
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            };

            using var process = Process.Start(psi);
            if (process is null)
            {
                return (false, "Failed to start elevated Zapret2 helper.");
            }

            await process.WaitForExitAsync();
            if (process.ExitCode == 0)
            {
                TryDelete(diagnosticPath);
                return (true, "Zapret2 helper completed");
            }

            var diagnostic = string.Empty;
            try
            {
                if (File.Exists(diagnosticPath))
                {
                    diagnostic = File.ReadAllText(diagnosticPath).Trim();
                }
            }
            catch
            {
            }
            finally
            {
                TryDelete(diagnosticPath);
            }

            return (false, diagnostic.IsNullOrEmpty()
                ? $"Zapret2 helper failed with exit code {process.ExitCode}."
                : $"Zapret2 helper failed with exit code {process.ExitCode}: {diagnostic}");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return (false, "Administrator permission was cancelled. Zapret2 was not started.");
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Zapret2 helper", ex);
            return (false, "Zapret2 helper failed.");
        }
    }

    private static bool TryReadOwnedState(out HelperState? state)
    {
        state = null;
        try
        {
            var path = GetStatePath();
            if (!File.Exists(path))
            {
                return false;
            }

            state = JsonSerializer.Deserialize<HelperState>(File.ReadAllText(path));
            return state is not null;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryReadState(string path, out HelperState? state)
    {
        state = null;
        try
        {
            if (!File.Exists(path))
            {
                return false;
            }
            state = JsonSerializer.Deserialize<HelperState>(File.ReadAllText(path));
            return state is not null;
        }
        catch
        {
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        {
            // Test-session request/state cleanup is best effort after owned-process cleanup.
        }
    }

    private static string GetOptimizationRuntimePath()
    {
        var overridePath = Environment.GetEnvironmentVariable("V2APP_W2_ZAPRET_RUNTIME_PATH");
        return overridePath.IsNullOrEmpty()
            ? GetRuntimePath()
            : Path.GetFullPath(overridePath);
    }

    private static string GetRuntimePath() => Path.Combine(Utils.GetBinPath(string.Empty), "zapret2", "runtime");

    private static string GetHelperPath() => Path.Combine(Utils.GetBinPath(string.Empty), "zapret2", "v2rayN.Zapret2Helper.exe");

    private static string GetRequestPath() => Utils.GetConfigPath(RequestFileName);

    private static string GetStatePath() => Utils.GetConfigPath(StateFileName);

    private sealed class HelperBatch
    {
        public List<string> RequestPaths { get; set; } = [];
    }

    private sealed class HelperRequest
    {
        public string RuntimePath { get; set; } = string.Empty;
        public string StatePath { get; set; } = string.Empty;
        public int OwnerPid { get; set; }
        public long OwnerStartTimeUtcTicks { get; set; }
        public string StrategyId { get; set; } = string.Empty;
        public List<string> TargetIPv4 { get; set; } = [];
        public List<string> TargetIPv6 { get; set; } = [];
        public int Port { get; set; }
        public string Payload { get; set; } = string.Empty;
        public string L7 { get; set; } = string.Empty;
        public string Positions { get; set; } = string.Empty;
        public int Repeats { get; set; }
        public string IpId { get; set; } = string.Empty;
        public string DestinationScope { get; set; } = "node";
        public int? InterfaceIndex { get; set; }
        public List<int> SourcePorts { get; set; } = [];
        public List<string> LuaDesync { get; set; } = [];
        public bool TestSession { get; set; }
    }

    private sealed class HelperState
    {
        public int? Pid { get; set; }
        public string StrategyId { get; set; } = string.Empty;
        public List<string> TargetIPv4 { get; set; } = [];
        public List<string> TargetIPv6 { get; set; } = [];
        public int Port { get; set; }
        public string DestinationScope { get; set; } = "node";
        public int? InterfaceIndex { get; set; }
        public List<int> SourcePorts { get; set; } = [];
        public bool TestSession { get; set; }
    }
}

internal sealed record Zapret2PendingTestSession(
    string SessionId,
    string RequestPath,
    string StatePath,
    string StrategyId,
    string StrategyName,
    IReadOnlyList<int> SourcePorts);

internal sealed record Zapret2TestSessionHandle(
    string SessionId,
    string RequestPath,
    string StatePath,
    int Pid,
    string StrategyId,
    IReadOnlyList<int> SourcePorts);
