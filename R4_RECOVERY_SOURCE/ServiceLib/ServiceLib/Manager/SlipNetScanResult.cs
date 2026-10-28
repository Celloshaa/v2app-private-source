namespace ServiceLib.Manager;

public sealed record SlipNetScanResult(bool Success, int ExitCode, string Output, string Message);
