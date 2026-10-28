using System.Collections.Generic;

namespace ServiceLib.Models.CoreConfigs;

public class Endpoints4Sbox : BaseServer4Sbox
{
	public bool? system { get; set; }

	public string? name { get; set; }

	public int? mtu { get; set; }

	public List<string> address { get; set; }

	public string private_key { get; set; }

	public int? listen_port { get; set; }

	public string? udp_timeout { get; set; }

	public int? workers { get; set; }

	public List<Peer4Sbox> peers { get; set; }

	public string? username { get; set; }

	public string? password { get; set; }

	public string? path { get; set; }

	public Dictionary<string, List<string>>? headers { get; set; }
}
