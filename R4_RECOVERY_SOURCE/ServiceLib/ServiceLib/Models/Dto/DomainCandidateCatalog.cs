using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public sealed class DomainCandidateCatalog
{
	public string Schema { get; set; } = "v2app.domain-candidates/v1";

	public List<DomainCandidateCatalogEntry> Candidates { get; set; } = new List<DomainCandidateCatalogEntry>();
}
