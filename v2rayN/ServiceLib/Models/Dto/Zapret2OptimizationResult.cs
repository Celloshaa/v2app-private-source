namespace ServiceLib.Models.Dto;

public sealed record Zapret2OptimizationResult(
    string StrategyId,
    string StrategyName,
    string Family,
    int Attempts,
    int Successes,
    double Reliability,
    double MedianTtfbMs,
    double JitterMs,
    double? ShortThroughputKibPerSec,
    string Evidence,
    bool Supported = true);

public sealed record Zapret2OptimizationRunResult(
    IReadOnlyList<Zapret2OptimizationResult> Results,
    string RemoteEndpoint,
    int Repetitions,
    string Summary)
{
    public IReadOnlyList<Zapret2OptimizationResult> Ranked => Results
        .Where(x => x.Supported)
        .OrderByDescending(x => x.Reliability)
        .ThenBy(x => x.MedianTtfbMs <= 0 ? double.MaxValue : x.MedianTtfbMs)
        .ThenBy(x => x.JitterMs)
        .ToList();
}

public sealed record Zapret2OptimizationProgress(
    string StrategyId,
    string StrategyName,
    string State,
    int Completed,
    int Total,
    Zapret2OptimizationResult? Result = null);
