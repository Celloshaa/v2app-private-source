using System;

namespace ServiceLib.Models.Dto;

public sealed class ConnectionLabStrategyItem
{
	public string NodeId { get; init; } = string.Empty;

	public string StrategyId { get; init; } = string.Empty;

	public string StrategyName { get; init; } = string.Empty;

	public string EffectiveBypassProfileId { get; init; } = string.Empty;

	public bool IsDirect { get; init; }

	public bool IsSlipNetNative { get; init; }

	public bool? RouteOnly { get; init; }

	public bool? EnableIPv6Address { get; init; }

	public BypassTestStatus? Status { get; init; }

	public long? ElapsedMs { get; init; }

	public string Evidence { get; init; } = "Not tested";

	public DateTimeOffset? TestedAtUtc { get; init; }

	public bool IsBest { get; init; }

	public string PairKey => ConnectionLabPairResult.MakeKey(NodeId, StrategyId);

	public string ResultLabel => Status?.ToString().ToUpperInvariant() ?? "NOT TESTED";

	public string ElapsedLabel
	{
		get
		{
			if (ElapsedMs.HasValue)
			{
				return $"{ElapsedMs} ms";
			}
			return "—";
		}
	}

	public string TestedLabel
	{
		get
		{
			if (TestedAtUtc.HasValue)
			{
				return $"tested {TestedAtUtc.Value.LocalDateTime:g}";
			}
			return string.Empty;
		}
	}

	public string BestLabel
	{
		get
		{
			if (!IsBest)
			{
				return string.Empty;
			}
			return "BEST";
		}
	}

	public bool CanUse => Status == BypassTestStatus.Pass;

	public bool HasDirectSettings
	{
		get
		{
			if (IsDirect && RouteOnly.HasValue)
			{
				return EnableIPv6Address.HasValue;
			}
			return false;
		}
	}
}
