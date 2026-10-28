using System.Collections.Generic;

namespace ServiceLib.Manager;

public sealed record PrivateDefaultPreferenceManifest
{
	public string Schema { get; init; } = string.Empty;

	public List<PrivateDefaultPreferenceEntry> Entries { get; init; } = new List<PrivateDefaultPreferenceEntry>();
}
