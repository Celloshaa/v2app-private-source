namespace ServiceLib.Models.Dto;

public sealed record BypassTestResult(string ProfileId, string ProfileName, BypassTestStatus Status, long ElapsedMs, string Evidence);
