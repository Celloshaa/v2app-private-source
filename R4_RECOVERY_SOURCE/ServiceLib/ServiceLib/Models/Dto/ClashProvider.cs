using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public record ClashProvider
{
	public string? name { get; init; }

	public List<ClashProxy>? proxies { get; init; }

	public string? type { get; init; }

	public string? vehicleType { get; init; }
}
