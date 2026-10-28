using System.Collections.Generic;

namespace ServiceLib.Models.CoreConfigs;

public class Outboundsettings4Ray
{
	public Response4Ray? response { get; set; }

	public int? userLevel { get; set; }

	public string? secretKey { get; set; }

	public object? address { get; set; }

	public int? port { get; set; }

	public string? user { get; set; }

	public string? pass { get; set; }

	public int? level { get; set; }

	public string? email { get; set; }

	public object? headers { get; set; }

	public List<WireguardPeer4Ray>? peers { get; set; }

	public bool? noKernelTun { get; set; }

	public int? mtu { get; set; }

	public List<int>? reserved { get; set; }

	public int? workers { get; set; }

	public int? version { get; set; }

	public List<string>? remoteDNS { get; set; }

	public string? id { get; set; }

	public int? alterId { get; set; }

	public string? security { get; set; }

	public string? encryption { get; set; }

	public string? flow { get; set; }

	public string? method { get; set; }

	public bool? ota { get; set; }

	public string? password { get; set; }

	public bool? uot { get; set; }
}
