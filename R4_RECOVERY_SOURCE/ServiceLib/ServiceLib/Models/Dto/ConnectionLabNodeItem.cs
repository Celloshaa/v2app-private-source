using System;
using System.Collections.Generic;
using System.Linq;

namespace ServiceLib.Models.Dto;

public sealed class ConnectionLabNodeItem
{
	public string NodeId { get; init; } = string.Empty;

	public string Remarks { get; init; } = string.Empty;

	public string Protocol { get; init; } = string.Empty;

	public string Transport { get; init; } = string.Empty;

	public string Security { get; init; } = string.Empty;

	public string AddressKind { get; init; } = string.Empty;

	public bool IsDomainBased { get; init; }

	public bool IsSlipNet { get; init; }

	public bool CanResolveDomains { get; init; }

	public bool CanScanSlipNet { get; init; }

	public IReadOnlyList<ConnectionLabStrategyItem> Strategies { get; init; } = Array.Empty<ConnectionLabStrategyItem>();

	public string TypeLabel => $"{Protocol} · {Transport} · {Security} · {AddressKind}";

	public string BestStrategyLabel
	{
		get
		{
			ConnectionLabStrategyItem connectionLabStrategyItem = Strategies.FirstOrDefault((ConnectionLabStrategyItem x) => x.IsBest);
			if (connectionLabStrategyItem == null)
			{
				return "No working result yet";
			}
			return "Best: " + connectionLabStrategyItem.StrategyName + " · " + connectionLabStrategyItem.ElapsedLabel;
		}
	}
}
