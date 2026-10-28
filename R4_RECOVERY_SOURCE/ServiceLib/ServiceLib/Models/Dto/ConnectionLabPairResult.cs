using System;

namespace ServiceLib.Models.Dto;

public sealed record ConnectionLabPairResult(string NodeId, string NodeRemarks, string StrategyId, string StrategyName, BypassTestStatus Status, long ElapsedMs, string Evidence, DateTimeOffset TestedAtUtc)
{
	public string PairKey => MakeKey(NodeId, StrategyId);

	public static string MakeKey(string nodeId, string strategyId)
	{
		return nodeId + "\u001f" + strategyId;
	}
}
