using System.Text.Json;
using ServiceLib.Handler;
using ServiceLib.Helper;
using ServiceLib.Manager;
using ServiceLib.Models;
using ServiceLib.Models.Dto;

namespace v2rayN.W2Research;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static async Task<int> Main(string[] args)
    {
        var options = Parse(args);
        if (options is null)
        {
            PrintUsage();
            return 2;
        }

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        var startedAt = DateTimeOffset.UtcNow;
        try
        {
            if (!AppManager.Instance.InitApp())
            {
                Console.Error.WriteLine("W2 research harness could not initialize the side-by-side V2App config.");
                return 3;
            }

            var node = await AppManager.Instance.GetProfileItem(options.NodeId);
            if (node is null)
            {
                Console.Error.WriteLine("Requested profile was not found in the side-by-side database.");
                return 4;
            }
            if (!BypassProfileManager.IsPhase1ZapretEligibleNode(node))
            {
                Console.Error.WriteLine("Requested profile is not eligible for Zapret2 TLS optimization.");
                return 5;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(options.OutputPath)!);
            Console.WriteLine($"W2 LIVE START mode={options.Mode} node={node.Remarks} repetitions={options.Repetitions}");

            object payload;
            if (options.Mode == "smoke")
            {
                var run = await ConnectionLabManager.Instance.RunPairAsync(
                    node,
                    BypassProfileManager.ZapretTlsGenericProfileId,
                    cts.Token);
                payload = new
                {
                    Schema = "v2app.w2-live-smoke/v2",
                    StartedAtUtc = startedAt,
                    FinishedAtUtc = DateTimeOffset.UtcNow,
                    Node = new { node.IndexId, node.Remarks, node.Network, node.StreamSecurity, node.Port },
                    Run = run
                };
                Console.WriteLine($"{run.Status} {run.ElapsedMs}ms {run.Evidence}");
            }
            else
            {
                var progress = new Progress<Zapret2OptimizationProgress>(update =>
                {
                    if (update.State == "COMPLETED")
                    {
                        Console.WriteLine($"W2 PROGRESS {update.Completed}/{update.Total} {update.StrategyId} reliability={update.Result?.Reliability:F2} median={update.Result?.MedianTtfbMs:F1}ms");
                    }
                });
                var run = await Zapret2OptimizationManager.Instance.RunAsync(
                    node,
                    options.Repetitions,
                    cts.Token,
                    progress);
                payload = new
                {
                    Schema = "v2app.w2-live-exhaustive/v1",
                    StartedAtUtc = startedAt,
                    FinishedAtUtc = DateTimeOffset.UtcNow,
                    Node = new { node.IndexId, node.Remarks, node.Network, node.StreamSecurity, node.Port },
                    Run = run
                };
                Console.WriteLine(run.Summary);
                foreach (var item in run.Ranked.Take(10))
                {
                    Console.WriteLine($"W2 TOP {item.StrategyId} reliability={item.Reliability:F2} median={item.MedianTtfbMs:F1}ms jitter={item.JitterMs:F1}ms throughputKiBps={item.ShortThroughputKibPerSec:F1}");
                }
            }

            await File.WriteAllTextAsync(options.OutputPath, JsonSerializer.Serialize(payload, JsonOptions), cts.Token);
            Console.WriteLine($"W2 LIVE RESULT {options.OutputPath}");
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("W2 live run cancelled; cleanup was requested.");
            return 130;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"W2 live run failed: {ex.GetType().Name}: {ex.Message}");
            return 1;
        }
        finally
        {
            await SQLiteHelper.Instance.DisposeDbConnectionAsync();
        }
    }

    private static Options? Parse(string[] args)
    {
        string? node = null;
        var mode = "full";
        var repetitions = Zapret2OptimizationManager.DefaultRepetitions;
        string? output = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--node" when i + 1 < args.Length:
                    node = args[++i];
                    break;
                case "--mode" when i + 1 < args.Length:
                    mode = args[++i].Trim().ToLowerInvariant();
                    break;
                case "--repetitions" when i + 1 < args.Length && int.TryParse(args[++i], out var parsed):
                    repetitions = parsed;
                    break;
                case "--output" when i + 1 < args.Length:
                    output = Path.GetFullPath(args[++i]);
                    break;
                default:
                    return null;
            }
        }

        if (string.IsNullOrWhiteSpace(node) || mode is not ("smoke" or "full") || repetitions <= 0)
        {
            return null;
        }

        output ??= Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "guiLogs",
            $"w2-live-{mode}-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.json");
        return new(node, mode, repetitions, output);
    }

    private static void PrintUsage()
    {
        Console.Error.WriteLine("Usage: v2rayN.W2Research --node <IndexId> [--mode smoke|full] [--repetitions N] [--output <path>]");
    }

    private sealed record Options(string NodeId, string Mode, int Repetitions, string OutputPath);
}
