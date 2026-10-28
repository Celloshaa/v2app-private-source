using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public record ClashProxy
{
	public record HistoryItem
	{
		public string? time { get; init; }

		public int delay { get; init; }
	}

	public List<string>? all { get; init; }

	public List<HistoryItem>? history { get; init; }

	public string? name { get; init; }

	public string? type { get; init; }

	public bool udp { get; init; }

	public string? now { get; init; }

	public int delay { get; init; }
}
