namespace ServiceLib.Models.Dto;

public sealed record ConnectionLabProgressUpdate(string NodeId, string StrategyId, ConnectionLabProgressState State, int CompletedCount, int TotalCount, ConnectionLabPairResult? Result = null);
