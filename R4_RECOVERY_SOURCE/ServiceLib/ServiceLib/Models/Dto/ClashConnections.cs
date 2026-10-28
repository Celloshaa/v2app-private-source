using System.Collections.Generic;

namespace ServiceLib.Models.Dto;

public record ClashConnections
{
	public ulong downloadTotal { get; init; }

	public ulong uploadTotal { get; init; }

	public List<ConnectionItem>? connections { get; init; }
}
