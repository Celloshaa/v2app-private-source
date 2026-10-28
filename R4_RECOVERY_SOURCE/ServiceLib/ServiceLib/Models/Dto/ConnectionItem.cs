using System;
using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public record ConnectionItem
{
	public string? id { get; init; }

	public MetadataItem? metadata { get; init; }

	public ulong upload { get; init; }

	public ulong download { get; init; }

	public DateTime start { get; init; }

	public List<string>? chains { get; init; }

	public string? rule { get; init; }

	public string? rulePayload { get; init; }
}
