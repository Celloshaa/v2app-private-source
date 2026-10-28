namespace ServiceLib.Models.Dto;

public record MetadataItem
{
	public string? network { get; init; }

	public string? type { get; init; }

	public string? sourceIP { get; init; }

	public string? destinationIP { get; init; }

	public string? sourcePort { get; init; }

	public string? destinationPort { get; init; }

	public string? host { get; init; }

	public string? nsMode { get; init; }

	public object? uid { get; init; }

	public string? process { get; init; }

	public string? processPath { get; init; }

	public string? remoteDestination { get; init; }

	public string? sniffHost { get; init; }
}
