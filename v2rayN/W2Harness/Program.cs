using System.Diagnostics;
using System.Text.Json;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;

namespace V2App.W2Harness;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var options = Parse(args);
        if (!AppManager.Instance.InitApp())
        {
            Console.Error.WriteLine("W2HARNESS: InitApp failed.");
            return 2;
        }

        var node = !string.IsNullOrWhiteSpace(options.IndexId)
            ? await AppManager.Instance.GetProfileItem(options.IndexId)
            : await AppManager.Instance.GetProfileItemViaRemarks(options.Remarks);
        if (node is null)
        {
            Console.Error.WriteLine($"W2HARNESS: profile not found: {options.IndexId ?? options.Remarks}");
            return 3;
        }

        var copiedStatePath = CopyActiveStateIfRequested(options.ActiveStateSource);
        using var cts = new CancellationTokenSource();
        if (options.CancelAfterMs is > 0)
        {
            cts.CancelAfter(options.CancelAfterMs.Value);
        }

        var before = SnapshotProcesses();
        SessionSnapshot? liveSnapshot = null;
        var snapshotOnce = 0;
        var progress = new InlineProgress<Zapret2OptimizationProgress>(update =>
        {
            Console.WriteLine($"W2PROGRESS {update.State} {update.StrategyId} {update.Completed}/{update.Total}");
            if (update.State == "TESTING" && Interlocked.Exchange(ref snapshotOnce, 1) == 0)
            {
                liveSnapshot = SnapshotSessions();
            }
        });

        Zapret2OptimizationRunResult? result = null;
        string? terminalError = null;
        var cancelled = false;
        try
        {
            result = await Zapret2OptimizationManager.Instance.RunAsync(
                node,
                Zapret2OptimizationManager.DefaultRepetitions,
                cts.Token,
                progress);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
            terminalError = "cancelled";
        }
        catch (Exception ex)
        {
            terminalError = $"{ex.GetType().Name}: {ex.Message}";
            Console.Error.WriteLine(ex);
        }
        finally
        {
            if (copiedStatePath is not null)
            {
                TryDelete(copiedStatePath);
            }
        }

        // Give owned child processes a short bounded interval to finish cleanup before residue proof.
        await Task.Delay(300);
        var after = SnapshotProcesses();
        var residue = SnapshotResidue(before);
        var report = new
        {
            StartedUtc = options.StartedUtc,
            FinishedUtc = DateTimeOffset.UtcNow,
            Profile = new { node.IndexId, node.Remarks, node.Address, node.Port, node.Network, node.StreamSecurity, node.Sni },
            Repetitions = Zapret2OptimizationManager.DefaultRepetitions,
            CancelAfterMs = options.CancelAfterMs,
            Cancelled = cancelled,
            TerminalError = terminalError,
            ProcessBefore = before,
            LiveSessionSnapshot = liveSnapshot,
            Result = result,
            ProcessAfter = after,
            Residue = residue
        };

        var output = Path.GetFullPath(options.Output);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        await File.WriteAllTextAsync(output, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"W2HARNESS_RESULT {output}");

        if (cancelled)
        {
            return residue.NewRuntimePids.Count == 0 && residue.OwnedHelperPids.Count == 0 && residue.W2Files.Count == 0 ? 20 : 21;
        }
        if (result is null || terminalError is not null)
        {
            return 4;
        }
        if (result.Results.Count != Zapret2OptimizationCatalog.BuildTlsForceSpace().Count
            || result.Results.Any(x => !x.Supported))
        {
            return 6;
        }
        if (residue.NewRuntimePids.Count > 0 || residue.OwnedHelperPids.Count > 0 || residue.W2Files.Count > 0)
        {
            return 5;
        }
        return 0;
    }

    private static string? CopyActiveStateIfRequested(string? source)
    {
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
        {
            return null;
        }
        var target = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "guiConfigs", "zapret2-helper-state.json");
        File.Copy(source, target, overwrite: true);
        return target;
    }

    private static ProcessSnapshot SnapshotProcesses()
    {
        var baseDir = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar);
        var all = new List<ProcessInfo>();
        foreach (var name in new[] { "winws2", "xray", "v2rayN.Zapret2Helper" })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        var path = process.MainModule?.FileName ?? string.Empty;
                        all.Add(new(process.Id, name, path, path.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)));
                    }
                    catch
                    {
                        all.Add(new(process.Id, name, string.Empty, false));
                    }
                }
            }
        }
        return new(all);
    }

    private static SessionSnapshot SnapshotSessions()
    {
        var configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "guiConfigs");
        var requests = Directory.GetFiles(configDir, "zapret2-w2-*-request.json")
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var sessions = new List<SessionInfo>();
        foreach (var requestPath in requests)
        {
            try
            {
                using var request = JsonDocument.Parse(File.ReadAllText(requestPath));
                var root = request.RootElement;
                var strategyId = root.GetProperty("StrategyId").GetString() ?? string.Empty;
                var sourcePorts = root.GetProperty("SourcePorts").EnumerateArray().Select(x => x.GetInt32()).ToArray();
                var statePath = root.GetProperty("StatePath").GetString() ?? string.Empty;
                int? pid = null;
                var alive = false;
                if (File.Exists(statePath))
                {
                    using var state = JsonDocument.Parse(File.ReadAllText(statePath));
                    if (state.RootElement.TryGetProperty("Pid", out var pidNode) && pidNode.ValueKind == JsonValueKind.Number)
                    {
                        pid = pidNode.GetInt32();
                        try
                        {
                            using var process = Process.GetProcessById(pid.Value);
                            alive = !process.HasExited;
                        }
                        catch
                        {
                        }
                    }
                }
                sessions.Add(new(strategyId, sourcePorts, pid, alive));
            }
            catch (Exception ex)
            {
                sessions.Add(new(Path.GetFileName(requestPath), [], null, false, ex.Message));
            }
        }

        var duplicatePorts = sessions.SelectMany(x => x.SourcePorts)
            .GroupBy(x => x)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .Order()
            .ToArray();
        return new(sessions, duplicatePorts);
    }

    private static ResidueSnapshot SnapshotResidue(ProcessSnapshot before)
    {
        var configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "guiConfigs");
        var runtimeOverride = Environment.GetEnvironmentVariable("V2APP_W2_ZAPRET_RUNTIME_PATH");
        var runtime = Path.GetFullPath(string.IsNullOrWhiteSpace(runtimeOverride)
            ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin", "zapret2", "runtime")
            : runtimeOverride);
        var expectedWinws = Path.GetFullPath(Path.Combine(runtime, "winws2.exe"));
        var baseline = before.Processes
            .Where(x => x.Name == "winws2" && !string.IsNullOrWhiteSpace(x.Path)
                && string.Equals(Path.GetFullPath(x.Path), expectedWinws, StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Pid)
            .ToHashSet();
        var newRuntimePids = new List<int>();
        foreach (var process in Process.GetProcessesByName("winws2"))
        {
            using (process)
            {
                try
                {
                    var path = process.MainModule?.FileName;
                    if (path is not null
                        && string.Equals(Path.GetFullPath(path), expectedWinws, StringComparison.OrdinalIgnoreCase)
                        && !baseline.Contains(process.Id))
                    {
                        newRuntimePids.Add(process.Id);
                    }
                }
                catch { }
            }
        }

        var baseDir = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar);
        var helperPids = new List<int>();
        foreach (var process in Process.GetProcessesByName("v2rayN.Zapret2Helper"))
        {
            using (process)
            {
                try
                {
                    var path = process.MainModule?.FileName;
                    if (path is not null && Path.GetFullPath(path).StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
                    {
                        helperPids.Add(process.Id);
                    }
                }
                catch { }
            }
        }

        var files = Directory.GetFiles(configDir, "zapret2-w2-*", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(x => x is not null)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList()!;
        return new(newRuntimePids.Order().ToList(), helperPids.Order().ToList(), files);
    }

    private static Options Parse(string[] args)
    {
        string? indexId = null;
        var remarks = "10-true-fronting-ws";
        var output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "evidence", $"w2-live-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
        string? activeState = null;
        int? cancelAfterMs = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--index-id" when i + 1 < args.Length: indexId = args[++i]; break;
                case "--remarks" when i + 1 < args.Length: remarks = args[++i]; break;
                case "--output" when i + 1 < args.Length: output = args[++i]; break;
                case "--active-state-source" when i + 1 < args.Length: activeState = args[++i]; break;
                case "--cancel-after-ms" when i + 1 < args.Length && int.TryParse(args[++i], out var ms): cancelAfterMs = ms; break;
                default: throw new ArgumentException($"Unknown/incomplete argument: {args[i]}");
            }
        }
        return new(indexId, remarks, output, activeState, cancelAfterMs, DateTimeOffset.UtcNow);
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { }
    }

    private sealed record Options(string? IndexId, string Remarks, string Output, string? ActiveStateSource, int? CancelAfterMs, DateTimeOffset StartedUtc);
    private sealed record ProcessSnapshot(IReadOnlyList<ProcessInfo> Processes);
    private sealed record ProcessInfo(int Pid, string Name, string Path, bool OwnedByHarnessDirectory);
    private sealed record SessionSnapshot(IReadOnlyList<SessionInfo> Sessions, IReadOnlyList<int> DuplicateSourcePorts);
    private sealed record SessionInfo(string StrategyId, IReadOnlyList<int> SourcePorts, int? Pid, bool Alive, string? Error = null);
    private sealed record ResidueSnapshot(IReadOnlyList<int> NewRuntimePids, IReadOnlyList<int> OwnedHelperPids, IReadOnlyList<string> W2Files);

    private sealed class InlineProgress<T>(Action<T> action) : IProgress<T>
    {
        public void Report(T value) => action(value);
    }
}
