using System;

namespace ServiceLib.Models.Dto;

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
