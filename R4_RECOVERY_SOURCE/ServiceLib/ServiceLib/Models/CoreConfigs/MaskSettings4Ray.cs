using System.Collections.Generic;

namespace ServiceLib.Models.CoreConfigs;

public class MaskSettings4Ray
{
	public string? header { get; set; }

	public string? value { get; set; }

	public string? password { get; set; }

	public string? url { get; set; }

	public List<string>? stunServers { get; set; }

	public string? packetSize { get; set; }

	public string? packets { get; set; }

	public string? length { get; set; }

	public string? delay { get; set; }

	public List<string>? lengths { get; set; }

	public List<string>? delays { get; set; }

	public int? maxSplit { get; set; }

	public int? reset { get; set; }

	public List<NoiseMask4Ray>? noise { get; set; }
}
