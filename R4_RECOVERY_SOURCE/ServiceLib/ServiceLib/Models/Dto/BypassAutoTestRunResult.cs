using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public sealed record BypassAutoTestRunResult(IReadOnlyList<BypassTestResult> Results, bool RestoredPreviousConnection, string Summary);
