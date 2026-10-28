namespace ServiceLib.Models.Dto;

public sealed record AvailabilityCheckResult(int Time, string Ip)
{
	public string? GetValidIp()
	{
		if (!(Ip == "none"))
		{
			return Ip;
		}
		return null;
	}
}
