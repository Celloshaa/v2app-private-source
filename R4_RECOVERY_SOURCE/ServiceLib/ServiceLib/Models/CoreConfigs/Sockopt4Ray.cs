using System.Text.Json.Serialization;

namespace ServiceLib.Models.CoreConfigs;

public class Sockopt4Ray
{
	public string? domainStrategy { get; set; }

	public string? dialerProxy { get; set; }

	[JsonPropertyName("interface")]
	public string? Interface { get; set; }

	public HappyEyeballs4Ray? happyEyeballs { get; set; }
}
