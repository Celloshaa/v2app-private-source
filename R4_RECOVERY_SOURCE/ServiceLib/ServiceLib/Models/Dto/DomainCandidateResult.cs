namespace ServiceLib.Models.Dto;

public sealed class DomainCandidateResult
{
	public string Candidate { get; init; } = string.Empty;

	public DomainCandidateStatus Status { get; init; }

	public string StatusText => Status switch
	{
		DomainCandidateStatus.Pass => "PASS", 
		DomainCandidateStatus.Timeout => "TIMEOUT", 
		DomainCandidateStatus.Fail => "FAIL", 
		_ => "NOT VERIFIED", 
	};

	public long ElapsedMs { get; init; }

	public string Evidence { get; init; } = string.Empty;

	public bool FullVerified { get; init; }

	public string Source { get; init; } = string.Empty;
}
