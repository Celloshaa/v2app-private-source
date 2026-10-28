namespace ServiceLib.Manager;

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
