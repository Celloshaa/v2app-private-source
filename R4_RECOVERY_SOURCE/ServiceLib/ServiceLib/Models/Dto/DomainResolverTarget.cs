using System;
using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public sealed class DomainResolverTarget
{
	public DomainCandidateField Field { get; init; }

	public string DisplayName { get; init; } = string.Empty;

	public string CurrentValue { get; init; } = string.Empty;

	public string TransportClass { get; init; } = string.Empty;

	public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
}
