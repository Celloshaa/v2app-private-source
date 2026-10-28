using ServiceLib.Enums;

namespace ServiceLib.Models.Entities;

public record ProtocolExtraItem
{
	public bool? Uot { get; init; }

	public string? CongestionControl { get; init; }

	public string? HttpHeaders { get; init; }

	public string? AlterId { get; init; }

	public string? VmessSecurity { get; init; }

	public string? Flow { get; init; }

	public string? VlessEncryption { get; init; }

	public string? SsMethod { get; init; }

	public string? WgPublicKey { get; init; }

	public string? WgPresharedKey { get; init; }

	public string? WgInterfaceAddress { get; init; }

	public string? WgReserved { get; init; }

	public int? WgMtu { get; init; }

	public string? WgDns { get; init; }

	public string? SalamanderPass { get; init; }

	public int? UpMbps { get; init; }

	public int? DownMbps { get; init; }

	public string? Ports { get; init; }

	public string? HopInterval { get; init; }

	public string? Hy2RealmUrl { get; init; }

	public string? GeckoMinPacketSize { get; init; }

	public string? GeckoMaxPacketSize { get; init; }

	public int? InsecureConcurrency { get; init; }

	public bool? NaiveQuic { get; init; }

	public string? MasquePath { get; init; }

	public string? MasqueHeaders { get; init; }

	public string? SlipNetDns { get; init; }

	public bool? SlipNetDirect { get; init; }

	public string? SlipNetHost { get; init; }

	public int? SlipNetPort { get; init; }

	public string? SlipNetUtls { get; init; }

	public int? SlipNetMaxQuerySize { get; init; }

	public int? SlipNetMaxQnameLen { get; init; }

	public string? SlipNetResolverMode { get; init; }

	public int? SlipNetSpreadCount { get; init; }

	public string? SlipNetVayRecordType { get; init; }

	public int? SlipNetVayRps { get; init; }

	public bool? SlipNetVayDnsttCompat { get; init; }

	public int? SlipNetVayIdleTimeout { get; init; }

	public int? SlipNetVayKeepalive { get; init; }

	public int? SlipNetVayUdpTimeout { get; init; }

	public int? SlipNetVayMaxLabels { get; init; }

	public int? SlipNetVayClientIdSize { get; init; }

	public string? GroupType { get; init; }

	public string? ChildItems { get; init; }

	public string? SubChildItems { get; init; }

	public string? Filter { get; init; }

	public EMultipleLoad? MultipleLoad { get; init; }

	public bool? IsSingboxEndpoint { get; init; }
}
