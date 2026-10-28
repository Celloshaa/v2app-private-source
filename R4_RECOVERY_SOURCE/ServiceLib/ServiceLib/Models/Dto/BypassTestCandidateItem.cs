namespace ServiceLib.Models.Dto;

public sealed class BypassTestCandidateItem
{
	public string ProfileId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public bool IsSelected { get; set; }

	public bool CanToggle { get; set; } = true;
}
