using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public record ClashProxies
{
	public Dictionary<string, ClashProxy> proxies { get; init; } = new Dictionary<string, ClashProxy>();
}
