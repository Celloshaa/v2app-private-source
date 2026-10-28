namespace ServiceLib.Models.Dto;

public sealed class Zapret2ProfileExport
{
	public string Schema { get; set; } = "v2app.zapret2-profile/v1";

	public Zapret2ProfileDefinition Profile { get; set; } = new Zapret2ProfileDefinition();
}
