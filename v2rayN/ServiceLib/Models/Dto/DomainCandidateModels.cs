namespace ServiceLib.Models.Dto;

public enum DomainCandidateField
{
    Sni,
    Host,
    GrpcAuthority
}

public enum DomainCandidateStatus
{
    Pass,
    Timeout,
    Fail,
    NotVerified,
    Error
}

public sealed class DomainCandidateCatalog
{
    public string Schema { get; set; } = "v2app.domain-candidates/v1";
    public List<DomainCandidateCatalogEntry> Candidates { get; set; } = [];
}

public sealed class DomainCandidateCatalogEntry
{
    public string Domain { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public int Priority { get; set; } = 100;
    public string Source { get; set; } = "bundled";
}

public sealed class DomainResolverTarget
{
    public DomainCandidateField Field { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string CurrentValue { get; init; } = string.Empty;
    public string TransportClass { get; init; } = string.Empty;
    public IReadOnlyList<string> Tags { get; init; } = [];
}

public sealed class DomainCandidatePlanItem
{
    public string Candidate { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
}

public sealed class DomainCandidateResult
{
    public string Candidate { get; init; } = string.Empty;
    public DomainCandidateStatus Status { get; init; }
    public string StatusText => Status switch
    {
        DomainCandidateStatus.Pass => "PASS",
        DomainCandidateStatus.Timeout => "TIMEOUT",
        DomainCandidateStatus.Fail => "FAIL",
        DomainCandidateStatus.Error => "ERROR",
        _ => "NOT VERIFIED (LEGACY)"
    };
    public long ElapsedMs { get; init; }
    public string Evidence { get; init; } = string.Empty;
    public bool FullVerified { get; init; }
    public string Source { get; init; } = string.Empty;
}

public sealed class DomainCandidateCacheEntry
{
    public string NodeId { get; set; } = string.Empty;
    public string TransportClass { get; set; } = string.Empty;
    public DomainCandidateField Field { get; set; }
    public string Candidate { get; set; } = string.Empty;
    public DomainCandidateStatus LastResult { get; set; }
    public DateTime LastVerifiedUtc { get; set; }
    public int SuccessCount { get; set; }
}

public sealed class ConnectionCapabilityItem
{
    public string Name { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
}

public sealed record DomainResolverRunResult(
    IReadOnlyList<DomainCandidateResult> Results,
    int ConsideredCount,
    int FullVerificationCount,
    bool PreviousConnectionRestored,
    string Summary);
