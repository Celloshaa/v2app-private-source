namespace ServiceLib.Models.CoreConfigs;

public abstract class BaseServer4Sbox : DialFields4Sbox
{
	public string type { get; set; }

	public string tag { get; set; }

	public string? server { get; set; }

	public int? server_port { get; set; }
}
