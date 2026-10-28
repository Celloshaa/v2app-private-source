using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public record ClashProviders
{
	public Dictionary<string, ClashProvider> providers { get; init; } = new Dictionary<string, ClashProvider>();
}
