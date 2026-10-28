using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public sealed class DomainCandidateCatalogEntry
{
	public string Domain { get; set; } = string.Empty;

	public List<string> Tags { get; set; } = new List<string>();

	public int Priority { get; set; } = 100;

	public string Source { get; set; } = "bundled";
}
