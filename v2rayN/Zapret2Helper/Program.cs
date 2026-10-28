using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace v2rayN.Zapret2Helper;

internal static class Program
{
    private const string WinDivertServiceName = "windivert";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Regex TokenRegex = new("^[A-Za-z0-9_.-]+$", RegexOptions.CultureInvariant);
    private static readonly Regex PositionsRegex = new("^[A-Za-z0-9,+\\-]+$", RegexOptions.CultureInvariant);
    private static readonly Regex LuaDesyncRegex = new("^[A-Za-z0-9_.,+\\-=#:]+$", RegexOptions.CultureInvariant);
    private static readonly Regex W2RequestFileRegex = new(
        "^zapret2-w2-(?<id>[a-f0-9]{32})-request\\.json$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    private static readonly IReadOnlyDictionary<string, string> TrustedRuntimeSha256 =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["winws2.exe"] = "BA4CECCDEA3576DA0A0991A50D7893EA911DE197281338132DBEC02A5B2FCF58",
            ["cygwin1.dll"] = "103104A52E5293CE418944725DF19E2BF81AD9269B9A120D71D39028E821499B",
            ["WinDivert.dll"] = "16ABD6A029E65557C6A309BEA7B13BF81FFF4E193567582E1CDDBF6719F323E0",
            ["WinDivert64.sys"] = "8DA085332782708D8767BCACE5327A6EC7283C17CFB85E40B03CD2323A90DDC2",
            [Path.Combine("lua", "zapret-lib.lua")] = "6BF528FEF1F0FC3C65E189216FC8A06BB873F6E25D1C29D2BFA4695A09B73440",
            [Path.Combine("lua", "zapret-antidpi.lua")] = "6D1FA9168E5DE1682FEF91FD174F68B58C50F6739EF00F42CA7DB2B940B6246D"
        };
    private static readonly HashSet<string> AllowedLuaFunctions = new(StringComparer.Ordinal)
    {
        "tcpseg", "multisplit", "multidisorder", "fake", "drop"
    };

    private static int Main(string[] args)
    {
        string? requestPath = null;
        try
        {
            if (args.Length < 2)
            {
                return Fail("Usage: v2rayN.Zapret2Helper <start|stop|cleanup|watch> <request.json>");
            }

            var command = args[0].Trim().ToLowerInvariant();
            requestPath = Path.GetFullPath(args[1]);
            TryDeleteDiagnostic(requestPath);
            if (command == "start-batch")
            {
                return StartBatch(requestPath);
            }
            if (command == "stop-batch")
            {
                return StopBatch(requestPath);
            }
            if (command == "watch-batch")
            {
                return WatchBatch(requestPath);
            }

            var request = ReadRequest(requestPath);
            return command switch
            {
                "start" => Start(request, requestPath),
                "stop" => Stop(request, removeDriver: !request.TestSession, sweepRuntimeProcesses: !request.TestSession),
                "cleanup" => Stop(request, removeDriver: !request.TestSession, sweepRuntimeProcesses: !request.TestSession),
                "watch" => WatchOwner(request),
                _ => Fail($"Unknown command: {command}")
            };
        }
        catch (Exception ex)
        {
            if (requestPath is not null)
            {
                TryWriteDiagnostic(requestPath, ex);
            }
            return Fail(ex.Message);
        }
    }

    private static string DiagnosticPath(string requestPath) => requestPath + ".error.txt";

    private static void TryDeleteDiagnostic(string requestPath)
    {
        try
        {
            File.Delete(DiagnosticPath(requestPath));
        }
        catch
        {
        }
    }

    private static void TryWriteDiagnostic(string requestPath, Exception ex)
    {
        try
        {
            File.WriteAllText(DiagnosticPath(requestPath), $"{ex.GetType().Name}: {ex.Message}{Environment.NewLine}{ex.StackTrace}");
        }
        catch
        {
        }
    }

    private static int StartBatch(string batchPath)
    {
        if (!File.Exists(batchPath))
        {
            throw new FileNotFoundException("Zapret2 W2 batch file was not found.", batchPath);
        }

        var batch = JsonSerializer.Deserialize<HelperBatch>(File.ReadAllText(batchPath))
            ?? throw new InvalidDataException("Zapret2 W2 batch file is empty.");
        if (batch.RequestPaths.Count == 0)
        {
            throw new InvalidDataException("Zapret2 W2 batch has no sessions.");
        }

        var started = new List<(HelperRequest Request, string Path)>();
        try
        {
            var batchDirectory = Path.GetDirectoryName(Path.GetFullPath(batchPath))
                ?? throw new InvalidDataException("Zapret2 W2 batch directory is unavailable.");
            foreach (var path in batch.RequestPaths
                         .Select(path => ValidateBatchRequestPath(batchDirectory, path))
                         .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var request = ReadRequest(path);
                if (!request.TestSession)
                {
                    throw new InvalidDataException("start-batch accepts W2 test sessions only.");
                }
                var code = Start(request, path, startWatchdog: false, waitForReadiness: false);
                if (code != 0)
                {
                    throw new InvalidOperationException($"W2 batch session failed: {request.StrategyId}");
                }
                started.Add((request, path));
                // Avoid a Cygwin/WinDivert startup stampede while keeping the batch effectively
                // concurrent. This replaces 800ms per-session readiness waits with a tiny burst
                // throttle and one final readiness window for the complete batch.
                Thread.Sleep(100);
            }
            Thread.Sleep(800);
            foreach (var item in started)
            {
                if (!File.Exists(item.Request.StatePath))
                {
                    throw new InvalidOperationException($"W2 batch readiness state missing: {item.Request.StrategyId}");
                }
                var state = JsonSerializer.Deserialize<HelperState>(File.ReadAllText(item.Request.StatePath));
                if (state?.Pid is null)
                {
                    throw new InvalidOperationException($"W2 batch readiness PID missing: {item.Request.StrategyId}");
                }
                try
                {
                    using var process = Process.GetProcessById(state.Pid);
                    if (process.HasExited)
                    {
                        throw new InvalidOperationException($"W2 batch process exited during readiness check: {item.Request.StrategyId}");
                    }
                }
                catch (ArgumentException)
                {
                    throw new InvalidOperationException($"W2 batch process exited during readiness check: {item.Request.StrategyId}");
                }
            }

            var watchPath = batchPath + ".watch.json";
            File.Copy(batchPath, watchPath, overwrite: true);
            StartBatchWatchdog(watchPath);
            return 0;
        }
        catch
        {
            foreach (var item in started)
            {
                Stop(item.Request, removeDriver: false, sweepRuntimeProcesses: false);
            }
            throw;
        }
    }

    private static int StopBatch(string batchPath)
    {
        if (!File.Exists(batchPath))
        {
            throw new FileNotFoundException("Zapret2 W2 batch file was not found.", batchPath);
        }

        var batch = JsonSerializer.Deserialize<HelperBatch>(File.ReadAllText(batchPath))
            ?? throw new InvalidDataException("Zapret2 W2 batch file is empty.");
        string? runtimePath = null;
        var batchDirectory = Path.GetDirectoryName(Path.GetFullPath(batchPath))
            ?? throw new InvalidDataException("Zapret2 W2 batch directory is unavailable.");
        foreach (var path in batch.RequestPaths
                     .Select(path => ValidateBatchRequestPath(batchDirectory, path))
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(path))
            {
                continue;
            }
            var request = ReadRequest(path);
            if (!request.TestSession)
            {
                throw new InvalidDataException("stop-batch accepts W2 test sessions only.");
            }
            runtimePath ??= request.RuntimePath;
            Stop(request, removeDriver: false, sweepRuntimeProcesses: false);
        }

        if (runtimePath is not null && !HasOwnedRuntimeProcess(runtimePath))
        {
            RemoveOwnedDriver(runtimePath);
        }
        return 0;
    }

    private static bool HasOwnedRuntimeProcess(string runtimePath)
    {
        var expectedWinws = Path.GetFullPath(Path.Combine(runtimePath, "winws2.exe"));
        foreach (var process in Process.GetProcessesByName("winws2"))
        {
            try
            {
                var actualPath = process.MainModule?.FileName;
                if (actualPath is not null && PathsEqual(actualPath, expectedWinws) && !process.HasExited)
                {
                    return true;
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
        return false;
    }

    private static HelperRequest ReadRequest(string requestPath)
    {
        if (!File.Exists(requestPath))
        {
            throw new FileNotFoundException("Zapret2 helper request file was not found.", requestPath);
        }

        var request = JsonSerializer.Deserialize<HelperRequest>(File.ReadAllText(requestPath))
            ?? throw new InvalidDataException("Zapret2 helper request is empty.");

        request.RuntimePath = GetTrustedRuntimePath();
        request.StatePath = GetOwnedStatePath(requestPath);

        if (request.Port is <= 0 or >= 65536)
        {
            throw new InvalidDataException("Invalid destination port.");
        }

        if (request.DestinationScope is not ("node" or "all"))
        {
            throw new InvalidDataException("Invalid destination scope.");
        }

        if (request.InterfaceIndex is <= 0)
        {
            request.InterfaceIndex = null;
        }

        ValidateAddresses(request.TargetIPv4, AddressFamily.InterNetwork, "IPv4");
        ValidateAddresses(request.TargetIPv6, AddressFamily.InterNetworkV6, "IPv6");

        if (request.DestinationScope == "node"
            && request.TargetIPv4.Count == 0
            && request.TargetIPv6.Count == 0)
        {
            throw new InvalidDataException("At least one target address is required for node destination scope.");
        }

        if (!request.StrategyId.StartsWith("builtin:zapret2:", StringComparison.Ordinal)
            && !request.StrategyId.StartsWith("custom:zapret2:", StringComparison.Ordinal)
            && !request.StrategyId.StartsWith("w2:", StringComparison.Ordinal))
        {
            throw new InvalidDataException("Unsupported Zapret2 profile identifier.");
        }

        if (!TokenRegex.IsMatch(request.Payload))
        {
            throw new InvalidDataException("Invalid Zapret2 payload token.");
        }

        if (!TokenRegex.IsMatch(request.L7))
        {
            throw new InvalidDataException("Invalid Zapret2 L7 token.");
        }

        if (!PositionsRegex.IsMatch(request.Positions))
        {
            throw new InvalidDataException("Invalid Zapret2 position expression.");
        }

        if (request.Repeats is < 1 or > 1000)
        {
            throw new InvalidDataException("Zapret2 repeats must be between 1 and 1000.");
        }

        if (request.IpId is not ("rnd" or "seq" or "zero"))
        {
            throw new InvalidDataException("Unsupported Zapret2 IP ID mode.");
        }

        request.SourcePorts = request.SourcePorts
            .Distinct()
            .Order()
            .ToList();
        if (request.SourcePorts.Any(port => port is <= 0 or >= 65536))
        {
            throw new InvalidDataException("Invalid Zapret2 source-port identity.");
        }
        if (request.TestSession && request.SourcePorts.Count == 0)
        {
            throw new InvalidDataException("W2 test sessions require at least one owned source port.");
        }

        foreach (var luaDesync in request.LuaDesync)
        {
            var luaError = string.Empty;
            if (!LuaDesyncRegex.IsMatch(luaDesync) || !TryValidateLuaDesync(luaDesync, out luaError))
            {
                throw new InvalidDataException(string.IsNullOrEmpty(luaError)
                    ? "Invalid Zapret2 Lua desync expression."
                    : luaError);
            }
        }

        return request;
    }

    private static void ValidateAddresses(IEnumerable<string> addresses, AddressFamily family, string label)
    {
        foreach (var text in addresses)
        {
            if (!IPAddress.TryParse(text, out var ip) || ip.AddressFamily != family)
            {
                throw new InvalidDataException($"Invalid {label} address.");
            }
        }
    }


    private static string GetTrustedRuntimePath()
    {
        var helperPath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(helperPath))
        {
            throw new InvalidOperationException("Zapret2 helper executable path is unavailable.");
        }

        var helperDirectory = Path.GetDirectoryName(Path.GetFullPath(helperPath))
            ?? throw new InvalidOperationException("Zapret2 helper directory is unavailable.");
        return Path.GetFullPath(Path.Combine(helperDirectory, "runtime"));
    }

    private static string GetOwnedStatePath(string requestPath)
    {
        var fullRequestPath = Path.GetFullPath(requestPath);
        var directory = Path.GetDirectoryName(fullRequestPath)
            ?? throw new InvalidDataException("Zapret2 request directory is unavailable.");
        var fileName = Path.GetFileName(fullRequestPath);
        if (fileName.Equals("zapret2-helper-request.json", StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(directory, "zapret2-helper-state.json");
        }

        var match = W2RequestFileRegex.Match(fileName);
        if (!match.Success)
        {
            throw new InvalidDataException("Zapret2 request filename is not owned by V2App.");
        }

        return Path.Combine(directory, $"zapret2-w2-{match.Groups["id"].Value}-state.json");
    }

    private static string ValidateBatchRequestPath(string batchDirectory, string requestPath)
    {
        var fullBatchDirectory = Path.GetFullPath(batchDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var fullRequestPath = Path.GetFullPath(requestPath);
        var requestDirectory = Path.GetDirectoryName(fullRequestPath)?
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!string.Equals(fullBatchDirectory, requestDirectory, StringComparison.OrdinalIgnoreCase)
            || !W2RequestFileRegex.IsMatch(Path.GetFileName(fullRequestPath)))
        {
            throw new InvalidDataException("Zapret2 W2 batch request path is outside the owned batch directory.");
        }
        return fullRequestPath;
    }

    private static void VerifyTrustedRuntime(string runtimePath)
    {
        foreach (var entry in TrustedRuntimeSha256)
        {
            var path = Path.Combine(runtimePath, entry.Key);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("Bundled Zapret2 runtime file is missing.", path);
            }

            using var stream = File.OpenRead(path);
            var actual = Convert.ToHexString(SHA256.HashData(stream));
            if (!CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(actual),
                    Convert.FromHexString(entry.Value)))
            {
                throw new InvalidDataException($"Bundled Zapret2 runtime file failed integrity verification: {entry.Key}");
            }
        }
    }

    private static bool TryValidateLuaDesync(string expression, out string error)
    {
        error = string.Empty;
        var parts = expression.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0 || !AllowedLuaFunctions.Contains(parts[0]))
        {
            error = "Unsupported Zapret2 Lua function.";
            return false;
        }

        var function = parts[0];
        var options = parts.Skip(1).ToList();
        if (function == "drop")
        {
            if (options.Count == 0) return true;
            error = "drop does not accept options.";
            return false;
        }

        if (function == "fake")
        {
            var sawBlob = false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var option in options)
            {
                if (!option.Contains('='))
                {
                    if (option is not ("tcp_md5" or "badsum" or "tcp_ts_up"))
                    {
                        error = $"Unsupported fake flag: {option}";
                        return false;
                    }
                    continue;
                }
                if (!TrySplitOption(option, out var key, out var value) || !seen.Add(key))
                {
                    error = "Invalid or duplicate fake option.";
                    return false;
                }
                switch (key)
                {
                    case "blob" when value == "fake_default_tls": sawBlob = true; break;
                    case "repeats" when int.TryParse(value, out var repeats) && repeats is >= 1 and <= 1000: break;
                    case "tcp_seq" or "tcp_ack" or "tcp_ts" when int.TryParse(value, out var numeric) && numeric is >= -1_000_000 and <= 1_000_000: break;
                    case "tcp_flags_unset" when value == "ACK": break;
                    case "tcp_flags_set" when value == "SYN": break;
                    default:
                        error = $"Unsupported fake option: {key}";
                        return false;
                }
            }
            if (!sawBlob) error = "fake requires blob=fake_default_tls.";
            return sawBlob;
        }

        var sawPos = false;
        var seenSplit = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in options)
        {
            if (!TrySplitOption(option, out var key, out var value) || !seenSplit.Add(key))
            {
                error = $"Invalid or duplicate {function} option.";
                return false;
            }
            switch (key)
            {
                case "pos" when PositionsRegex.IsMatch(value): sawPos = true; break;
                case "seqovl" when PositionsRegex.IsMatch(value): break;
                case "ip_id" when function == "tcpseg" && value is ("rnd" or "seq" or "zero"): break;
                case "repeats" when function == "tcpseg" && int.TryParse(value, out var repeats) && repeats is >= 1 and <= 1000: break;
                default:
                    error = $"Unsupported {function} option: {key}";
                    return false;
            }
        }
        if (!sawPos) error = $"{function} requires pos=...";
        return sawPos;
    }

    private static bool TrySplitOption(string option, out string key, out string value)
    {
        var index = option.IndexOf('=');
        if (index <= 0 || index == option.Length - 1)
        {
            key = string.Empty;
            value = string.Empty;
            return false;
        }
        key = option[..index];
        value = option[(index + 1)..];
        return true;
    }

    private static int Start(
        HelperRequest request,
        string requestPath,
        bool startWatchdog = true,
        bool waitForReadiness = true)
    {
        if (request.OwnerPid <= 0 || request.OwnerStartTimeUtcTicks <= 0)
        {
            throw new InvalidDataException("Zapret2 owner identity is missing.");
        }

        Stop(request, removeDriver: !request.TestSession, sweepRuntimeProcesses: !request.TestSession);

        VerifyTrustedRuntime(request.RuntimePath);
        var winws = Path.Combine(request.RuntimePath, "winws2.exe");
        var winDivertDll = Path.Combine(request.RuntimePath, "WinDivert.dll");
        var winDivertDriver = Path.Combine(request.RuntimePath, "WinDivert64.sys");
        var luaLib = Path.Combine(request.RuntimePath, "lua", "zapret-lib.lua");
        var luaAnti = Path.Combine(request.RuntimePath, "lua", "zapret-antidpi.lua");

        var existingDriver = GetWinDivertImagePath();
        if (existingDriver is not null
            && !PathsEqual(existingDriver, winDivertDriver)
            && !FilesMatchSha256(existingDriver, winDivertDriver))
        {
            throw new InvalidOperationException(
                $"A different WinDivert driver owned by another installation is already present: {existingDriver}. "
                + "It was left untouched; stop/remove it explicitly before using this bundled Zapret2 runtime.");
        }

        var rawFilter = BuildRawFilter(request);
        var args = new List<string>
        {
            rawFilter,
            $"--lua-init=@{luaLib}",
            $"--lua-init=@{luaAnti}",
            $"--filter-tcp={request.Port}",
            $"--filter-l7={request.L7}",
            $"--payload={request.Payload}"
        };
        if (request.LuaDesync.Count > 0)
        {
            args.AddRange(request.LuaDesync.Select(x => $"--lua-desync={x}"));
        }
        else
        {
            args.Add($"--lua-desync=tcpseg:pos={request.Positions}:ip_id={request.IpId}:repeats={request.Repeats}");
        }

        var psi = new ProcessStartInfo
        {
            FileName = winws,
            WorkingDirectory = request.RuntimePath,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start bundled winws2.");
        if (waitForReadiness)
        {
            Thread.Sleep(800);
            if (process.HasExited)
            {
                throw new InvalidOperationException($"Bundled winws2 exited during readiness check with code {process.ExitCode}.");
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(request.StatePath)!);
        var state = new HelperState
        {
            Pid = process.Id,
            OwnerPid = request.OwnerPid,
            OwnerStartTimeUtcTicks = request.OwnerStartTimeUtcTicks,
            RuntimePath = request.RuntimePath,
            WinwsPath = winws,
            StrategyId = request.StrategyId,
            TargetIPv4 = request.TargetIPv4,
            TargetIPv6 = request.TargetIPv6,
            Port = request.Port,
            DestinationScope = request.DestinationScope,
            InterfaceIndex = request.InterfaceIndex,
            SourcePorts = request.SourcePorts,
            TestSession = request.TestSession,
            StartedAtUtc = DateTimeOffset.UtcNow
        };
        File.WriteAllText(request.StatePath, JsonSerializer.Serialize(state, JsonOptions));
        if (startWatchdog)
        {
            try
            {
                StartWatchdog(requestPath);
            }
            catch
            {
                Stop(request, removeDriver: !request.TestSession, sweepRuntimeProcesses: !request.TestSession);
                throw;
            }
        }
        return 0;
    }

    private static void StartWatchdog(string requestPath)
    {
        var helperPath = Environment.ProcessPath;
        if (helperPath is null || !File.Exists(helperPath))
        {
            throw new InvalidOperationException("Zapret2 watchdog helper path is unavailable.");
        }

        var psi = new ProcessStartInfo
        {
            FileName = helperPath,
            WorkingDirectory = Path.GetDirectoryName(helperPath)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        psi.ArgumentList.Add("watch");
        psi.ArgumentList.Add(requestPath);

        using var watchdog = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start Zapret2 owner watchdog.");
    }

    private static void StartBatchWatchdog(string watchPath)
    {
        var helperPath = Environment.ProcessPath;
        if (helperPath is null || !File.Exists(helperPath))
        {
            throw new InvalidOperationException("Zapret2 batch watchdog helper path is unavailable.");
        }

        var psi = new ProcessStartInfo
        {
            FileName = helperPath,
            WorkingDirectory = Path.GetDirectoryName(helperPath)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        psi.ArgumentList.Add("watch-batch");
        psi.ArgumentList.Add(watchPath);

        using var watchdog = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start Zapret2 batch owner watchdog.");
    }

    private static int WatchBatch(string watchPath)
    {
        try
        {
            var batch = JsonSerializer.Deserialize<HelperBatch>(File.ReadAllText(watchPath))
                ?? throw new InvalidDataException("Zapret2 W2 watch batch is empty.");
            var batchDirectory = Path.GetDirectoryName(Path.GetFullPath(watchPath))
                ?? throw new InvalidDataException("Zapret2 W2 watch directory is unavailable.");
            var requests = batch.RequestPaths
                .Select(path => ValidateBatchRequestPath(batchDirectory, path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(ReadRequest)
                .ToList();
            if (requests.Count == 0)
            {
                return 0;
            }

            var first = requests[0];
            if (first.OwnerPid <= 0 || first.OwnerStartTimeUtcTicks <= 0)
            {
                return Fail("Zapret2 W2 batch owner identity is missing.");
            }

            while (requests.Any(request => File.Exists(request.StatePath)))
            {
                if (!OwnerStillMatches(first.OwnerPid, first.OwnerStartTimeUtcTicks))
                {
                    string? runtimePath = null;
                    foreach (var request in requests)
                    {
                        runtimePath ??= request.RuntimePath;
                        Stop(request, removeDriver: false, sweepRuntimeProcesses: false);
                    }
                    if (runtimePath is not null && !HasOwnedRuntimeProcess(runtimePath))
                    {
                        RemoveOwnedDriver(runtimePath);
                    }
                    return 0;
                }
                Thread.Sleep(100);
            }
            return 0;
        }
        finally
        {
            try { File.Delete(watchPath); } catch { }
        }
    }

    private static int WatchOwner(HelperRequest request)
    {
        if (request.OwnerPid <= 0 || request.OwnerStartTimeUtcTicks <= 0)
        {
            return Fail("Zapret2 owner identity is missing.");
        }

        while (File.Exists(request.StatePath))
        {
            if (!OwnerStillMatches(request.OwnerPid, request.OwnerStartTimeUtcTicks))
            {
                return Stop(request, removeDriver: !request.TestSession, sweepRuntimeProcesses: !request.TestSession);
            }
            Thread.Sleep(500);
        }

        return 0;
    }

    private static bool OwnerStillMatches(int pid, long startTimeUtcTicks)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited
                && process.StartTime.ToUniversalTime().Ticks == startTimeUtcTicks;
        }
        catch
        {
            return false;
        }
    }

    private static string BuildRawFilter(HelperRequest request)
    {
        var interfaceExpr = request.InterfaceIndex is null ? string.Empty : $"&&ifIdx=={request.InterfaceIndex.Value}";
        var outPortExpr = request.SourcePorts.Count == 0
            ? string.Empty
            : $"&&({string.Join("||", request.SourcePorts.Select(port => $"tcp.SrcPort=={port}"))})";
        var inPortExpr = request.SourcePorts.Count == 0
            ? string.Empty
            : $"&&({string.Join("||", request.SourcePorts.Select(port => $"tcp.DstPort=={port}"))})";

        if (request.DestinationScope == "all")
        {
            return $"--wf-raw=(outbound&&tcp.DstPort=={request.Port}{outPortExpr}{interfaceExpr})||(inbound&&tcp.SrcPort=={request.Port}{inPortExpr}{interfaceExpr})";
        }

        var outTerms = new List<string>();
        var inTerms = new List<string>();

        outTerms.AddRange(request.TargetIPv4.Select(ip => $"ip.DstAddr=={ip}"));
        inTerms.AddRange(request.TargetIPv4.Select(ip => $"ip.SrcAddr=={ip}"));
        outTerms.AddRange(request.TargetIPv6.Select(ip => $"ipv6.DstAddr=={ip}"));
        inTerms.AddRange(request.TargetIPv6.Select(ip => $"ipv6.SrcAddr=={ip}"));

        var outExpr = string.Join("||", outTerms);
        var inExpr = string.Join("||", inTerms);
        return $"--wf-raw=(outbound&&tcp.DstPort=={request.Port}{outPortExpr}&&({outExpr}){interfaceExpr})||(inbound&&tcp.SrcPort=={request.Port}{inPortExpr}&&({inExpr}){interfaceExpr})";
    }

    private static int Stop(HelperRequest request, bool removeDriver, bool sweepRuntimeProcesses)
    {
        var expectedWinws = Path.GetFullPath(Path.Combine(request.RuntimePath, "winws2.exe"));

        if (File.Exists(request.StatePath))
        {
            try
            {
                var state = JsonSerializer.Deserialize<HelperState>(File.ReadAllText(request.StatePath));
                if (state is not null)
                {
                    KillIfOwned(state.Pid, expectedWinws);
                }
            }
            catch
            {
                // Fall through to exact-path process sweep.
            }
        }

        if (sweepRuntimeProcesses)
        {
            foreach (var process in Process.GetProcessesByName("winws2"))
            {
                try
                {
                    var actualPath = process.MainModule?.FileName;
                    if (actualPath is not null
                        && string.Equals(Path.GetFullPath(actualPath), expectedWinws, StringComparison.OrdinalIgnoreCase))
                    {
                        process.Kill(entireProcessTree: true);
                        process.WaitForExit(3000);
                    }
                }
                catch
                {
                    // Ignore processes we cannot inspect; never kill a process without exact-path proof.
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        try
        {
            File.Delete(request.StatePath);
        }
        catch
        {
            // The state file is advisory; exact-path process ownership is authoritative.
        }

        if (removeDriver)
        {
            RemoveOwnedDriver(request.RuntimePath);
        }

        return 0;
    }

    private static void KillIfOwned(int pid, string expectedPath)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            var actualPath = process.MainModule?.FileName;
            if (actualPath is null
                || !string.Equals(Path.GetFullPath(actualPath), expectedPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            process.Kill(entireProcessTree: true);
            process.WaitForExit(3000);
        }
        catch (ArgumentException)
        {
            // Already exited.
        }
    }

    private static void RemoveOwnedDriver(string runtimePath)
    {
        var imagePath = GetWinDivertImagePath();
        if (imagePath is null)
        {
            return;
        }

        var expected = Path.Combine(runtimePath, "WinDivert64.sys");
        if (!PathsEqual(imagePath, expected))
        {
            return;
        }

        RunSc("stop", WinDivertServiceName);
        RunSc("delete", WinDivertServiceName);
    }

    private static string? GetWinDivertImagePath()
    {
        using var key = Registry.LocalMachine.OpenSubKey(
            $@"SYSTEM\CurrentControlSet\Services\{WinDivertServiceName}");
        var value = key?.GetValue("ImagePath") as string;
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim().Trim('"');
        if (normalized.StartsWith(@"\??\", StringComparison.Ordinal))
        {
            normalized = normalized[4..];
        }

        return Path.GetFullPath(normalized);
    }

    private static bool FilesMatchSha256(string left, string right)
    {
        try
        {
            using var leftStream = File.OpenRead(left);
            using var rightStream = File.OpenRead(right);
            var leftHash = SHA256.HashData(leftStream);
            var rightHash = SHA256.HashData(rightStream);
            return CryptographicOperations.FixedTimeEquals(leftHash, rightHash);
        }
        catch
        {
            return false;
        }
    }

    private static bool PathsEqual(string left, string right)
    {
        return string.Equals(
            Path.GetFullPath(left),
            Path.GetFullPath(right),
            StringComparison.OrdinalIgnoreCase);
    }

    private static void RunSc(string verb, string serviceName)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "sc.exe"),
                UseShellExecute = false,
                CreateNoWindow = true,
                Arguments = $"{verb} {serviceName}"
            });
            process?.WaitForExit(3000);
        }
        catch
        {
            // Driver cleanup is best-effort here; caller verifies no owned winws2 remains.
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }

    private sealed class HelperBatch
    {
        public List<string> RequestPaths { get; set; } = [];
    }

    private sealed class HelperRequest
    {
        [JsonIgnore]
        public string RuntimePath { get; set; } = string.Empty;
        [JsonIgnore]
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
        public int Pid { get; set; }
        public int OwnerPid { get; set; }
        public long OwnerStartTimeUtcTicks { get; set; }
        public string RuntimePath { get; set; } = string.Empty;
        public string WinwsPath { get; set; } = string.Empty;
        public string StrategyId { get; set; } = string.Empty;
        public List<string> TargetIPv4 { get; set; } = [];
        public List<string> TargetIPv6 { get; set; } = [];
        public int Port { get; set; }
        public string DestinationScope { get; set; } = "node";
        public int? InterfaceIndex { get; set; }
        public List<int> SourcePorts { get; set; } = [];
        public bool TestSession { get; set; }
        public DateTimeOffset StartedAtUtc { get; set; }
    }
}
