using System;
using System.Collections.Generic;

namespace ServiceLib.Models.Configs;

[Serializable]
public class Fragment4RayItem
{
	public string? Packets { get; set; }

	public List<string>? Lengths { get; set; }

	public List<string>? Delays { get; set; }

	public string? MaxSplit { get; set; }

	public string? Length { get; set; }

	public string? Interval { get; set; }
}
