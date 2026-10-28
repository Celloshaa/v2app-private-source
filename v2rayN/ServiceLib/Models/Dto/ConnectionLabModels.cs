namespace ServiceLib.Models.Dto;

public sealed class ConnectionLabStrategyItem
{
    public string NodeId { get; init; } = string.Empty;
    public string StrategyId { get; init; } = string.Empty;
    public string StrategyName { get; init; } = string.Empty;
    public string EffectiveBypassProfileId { get; init; } = string.Empty;
    public bool IsDirect { get; init; }
    public bool IsSlipNetNative { get; init; }
    public bool? RouteOnly { get; init; }
    public bool? EnableIPv6Address { get; init; }
    public BypassTestStatus? Status { get; init; }
    public long? ElapsedMs { get; init; }
    public string Evidence { get; init; } = "Not tested";
    public ConnectionLabResultStage ResultStage { get; init; } = ConnectionLabResultStage.NotTested;
    public ConnectionLabFailureCategory FailureCategory { get; init; } = ConnectionLabFailureCategory.None;
    public string Reason { get; init; } = "Run Normal or Cloudflare Test";
    public ConnectionLabProbeTarget? ProbeTarget { get; init; }
    public DateTimeOffset? TestedAtUtc { get; init; }
    public bool IsBest { get; init; }

    public string PairKey => ConnectionLabPairResult.MakeKey(NodeId, StrategyId);
    public string ResultLabel => Status?.ToString().ToUpperInvariant() ?? "NOT TESTED";
    public string ElapsedLabel => ElapsedMs is null ? "—" : $"{ElapsedMs} ms";
    public string TestedLabel => TestedAtUtc is null ? string.Empty : $"tested {TestedAtUtc.Value.LocalDateTime:g}";
    public string BestLabel => IsBest ? "BEST" : string.Empty;
    public bool CanUse => Status == BypassTestStatus.Pass;
    public bool HasDirectSettings => IsDirect && RouteOnly.HasValue && EnableIPv6Address.HasValue;
}

public sealed class ConnectionLabNodeItem
{
    public string NodeId { get; init; } = string.Empty;
    public string Remarks { get; init; } = string.Empty;
    public string Protocol { get; init; } = string.Empty;
    public string Transport { get; init; } = string.Empty;
    public string Security { get; init; } = string.Empty;
    public string AddressKind { get; init; } = string.Empty;
    public bool IsDomainBased { get; init; }
    public bool IsSlipNet { get; init; }
    public bool CanResolveDomains { get; init; }
    public bool CanScanSlipNet { get; init; }
    public IReadOnlyList<ConnectionLabStrategyItem> Strategies { get; init; } = [];

    public string TypeLabel => $"{Protocol} · {Transport} · {Security} · {AddressKind}";
    public string BestStrategyLabel
        => Strategies.FirstOrDefault(x => x.IsBest) is { } best
            ? $"Best: {best.StrategyName} · {best.ElapsedLabel}"
            : "No working result yet";
}


public enum ConnectionLabResultStage
{
    NotTested,
    IsolationGuard,
    Preparation,
    Configuration,
    CoreStartup,
    SocksReadiness,
    NormalEgress,
    CloudflareHttp2Tls,
    Runtime
}

public enum ConnectionLabFailureCategory
{
    None,
    Isolation,
    Setup,
    Configuration,
    CoreStartup,
    SocksReadiness,
    Timeout,
    Settings,
    Network,
    Egress,
    Runtime
}

public sealed record ConnectionLabPairResult(
    string NodeId,
    string NodeRemarks,
    string StrategyId,
    string StrategyName,
    BypassTestStatus Status,
    long ElapsedMs,
    string Evidence,
    DateTimeOffset TestedAtUtc,
    ConnectionLabResultStage ResultStage = ConnectionLabResultStage.NotTested,
    ConnectionLabFailureCategory FailureCategory = ConnectionLabFailureCategory.None,
    string Reason = "",
    ConnectionLabProbeTarget? ProbeTarget = null)
{
    public string PairKey => MakeKey(NodeId, StrategyId);

    public static string MakeKey(string nodeId, string strategyId)
        => $"{nodeId}\u001f{strategyId}";
}

public enum ConnectionLabProgressState
{
    Testing,
    Completed
}

public enum ConnectionLabProbeTarget
{
    Normal,
    CloudflareTunnel
}

public sealed record ConnectionLabProgressUpdate(
    string NodeId,
    string StrategyId,
    ConnectionLabProgressState State,
    int CompletedCount,
    int TotalCount,
    ConnectionLabPairResult? Result = null,
    string? Stage = null,
    string? Detail = null);

public sealed record ConnectionLabRunResult(
    IReadOnlyList<ConnectionLabPairResult> Results,
    bool RestoredPreviousConnection,
    string Summary);
