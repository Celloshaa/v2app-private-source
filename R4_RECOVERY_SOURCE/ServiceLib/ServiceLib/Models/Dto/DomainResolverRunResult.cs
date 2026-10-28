using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public sealed record DomainResolverRunResult(IReadOnlyList<DomainCandidateResult> Results, int ConsideredCount, int FullVerificationCount, bool PreviousConnectionRestored, string Summary);
