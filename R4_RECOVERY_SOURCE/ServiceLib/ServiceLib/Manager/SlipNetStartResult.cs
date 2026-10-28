namespace ServiceLib.Manager;

public sealed record SlipNetStartResult(bool Success, string BridgeHost, int LocalPort, string Message);
