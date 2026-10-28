using System;
using System.Collections.Generic;

namespace ServiceLib.Models.Configs;

[Serializable]
public class CheckUpdateItem
{
	public bool UpdateViaProxy { get; set; } = true;

	public List<string>? SelectedCoreTypes { get; set; }

	public List<string>? CheckPreReleaseCoreTypes { get; set; }
}
