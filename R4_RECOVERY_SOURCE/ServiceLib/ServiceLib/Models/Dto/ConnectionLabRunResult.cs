using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public sealed record ConnectionLabRunResult(IReadOnlyList<ConnectionLabPairResult> Results, bool RestoredPreviousConnection, string Summary);
