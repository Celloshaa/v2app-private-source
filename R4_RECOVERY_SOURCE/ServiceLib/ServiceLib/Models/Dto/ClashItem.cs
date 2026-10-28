using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public record ClashItem
{
	public Dictionary<string, ClashProxy> Proxies { get; init; } = new Dictionary<string, ClashProxy>();

	public Dictionary<string, string> ProviderIndexMap { get; init; } = new Dictionary<string, string>();

	public bool IsEmpty()
	{
		return Proxies.Count == 0;
	}
}
