using System;

namespace ServiceLib.Models.Configs;

[Serializable]
public class HappyEyeballs4RayItem
{
	public int? TryDelayMs { get; set; }

	public bool? PrioritizeIPv6 { get; set; }

	public int? Interleave { get; set; }

	public int? MaxConcurrentTry { get; set; }
}
