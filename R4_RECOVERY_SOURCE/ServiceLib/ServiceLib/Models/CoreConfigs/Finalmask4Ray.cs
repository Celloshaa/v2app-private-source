using System.Collections.Generic;

namespace ServiceLib.Models.CoreConfigs;

public class Finalmask4Ray
{
	public List<Mask4Ray>? tcp { get; set; }

	public List<Mask4Ray>? udp { get; set; }

	public QuicParams4Ray? quicParams { get; set; }
}
