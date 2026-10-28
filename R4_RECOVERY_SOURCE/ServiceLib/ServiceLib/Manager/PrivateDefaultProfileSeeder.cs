using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Handler;
using ServiceLib.Handler.Fmt;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Entities;

namespace ServiceLib.Manager;

public static class PrivateDefaultProfileSeeder
{
	private const string RelativeSeedPath = "defaults/default-imports.txt";

	private const string RelativePreferencePath = "defaults/default-preferences.json";

	private const string MarkerFileName = "v2app-private-defaults-v1.seeded";

	private const string PreferenceSchema = "v2app.private-default-preferences/v1";

	public static async Task<int> SeedIfPresentAsync(Config config)
	{
		string path = Path.Combine(AppContext.BaseDirectory, "defaults/default-imports.txt".Replace('/', Path.DirectorySeparatorChar));
		if (!File.Exists(path))
		{
			return 0;
		}
		string markerPath = Utils.GetConfigPath("v2app-private-defaults-v1.seeded");
		if (File.Exists(markerPath))
		{
			return 0;
		}
		try
		{
			string[] seedLines = await File.ReadAllLinesAsync(path);
			List<ProfileItem> existingProfiles = (await AppManager.Instance.ProfileItems(string.Empty)) ?? new List<ProfileItem>();
			List<string> list = SelectMissingSeedLines(seedLines, existingProfiles).ToList();
			int imported = 0;
			if (list.Count > 0)
			{
				imported = await ConfigHandler.AddBatchServers(config, string.Join(Environment.NewLine, list), string.Empty, isSub: false);
				if (imported < 0)
				{
					return imported;
				}
			}
			int preferencesApplied = 0;
			string path2 = Path.Combine(AppContext.BaseDirectory, "defaults/default-preferences.json".Replace('/', Path.DirectorySeparatorChar));
			if (File.Exists(path2))
			{
				PrivateDefaultPreferenceManifest manifest = LoadPreferenceManifest(await File.ReadAllTextAsync(path2));
				if ((object)manifest != null)
				{
					List<ProfileItem> list2 = (await AppManager.Instance.ProfileItems(string.Empty)) ?? new List<ProfileItem>();
					foreach (var assignment in ResolvePreferenceAssignments(seedLines, list2, manifest))
					{
						ProfileItem profileItem = list2.FirstOrDefault((ProfileItem x) => x.IndexId == assignment.NodeId);
						if (profileItem != null && BypassProfileManager.IsCompatible(profileItem, assignment.PreferredProfileId))
						{
							BypassProfileManager.Instance.SetPreferredProfileId(assignment.NodeId, assignment.PreferredProfileId);
							preferencesApplied = checked(preferencesApplied + 1);
						}
					}
				}
			}
			Directory.CreateDirectory(Path.GetDirectoryName(markerPath));
			await File.WriteAllTextAsync(markerPath, JsonSerializer.Serialize(new
			{
				schema = "v2app.private-defaults/v1",
				imported = imported,
				preferencesApplied = preferencesApplied,
				completedAtUtc = DateTimeOffset.UtcNow
			}));
			Logging.SaveLog($"Private defaults seed complete imported={imported} preferences={preferencesApplied}");
			return imported;
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Private defaults seed failed", ex);
			return -1;
		}
	}

	internal static IReadOnlyList<string> SelectMissingSeedLines(IEnumerable<string> lines, IEnumerable<ProfileItem> existingProfiles)
	{
		HashSet<string> hashSet = new HashSet<string>(from uri in existingProfiles.Select(FmtHandler.GetShareUri)
			where !uri.IsNullOrEmpty()
			select (uri), StringComparer.Ordinal);
		List<string> list = new List<string>();
		foreach (string line in lines)
		{
			string text = line.Trim();
			if (text.IsNullOrEmpty() || text.StartsWith('#'))
			{
				continue;
			}
			string msg;
			ProfileItem profileItem = FmtHandler.ResolveConfig(text, out msg);
			if (profileItem != null)
			{
				string shareUri = FmtHandler.GetShareUri(profileItem);
				if (!shareUri.IsNullOrEmpty() && hashSet.Add(shareUri))
				{
					list.Add(text);
				}
			}
		}
		return list;
	}

	internal static PrivateDefaultPreferenceManifest? LoadPreferenceManifest(string json)
	{
		if (json.IsNullOrEmpty())
		{
			return null;
		}
		try
		{
			PrivateDefaultPreferenceManifest privateDefaultPreferenceManifest = JsonSerializer.Deserialize<PrivateDefaultPreferenceManifest>(json, new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			});
			if (privateDefaultPreferenceManifest?.Schema != "v2app.private-default-preferences/v1")
			{
				return null;
			}
			return privateDefaultPreferenceManifest;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	internal static IReadOnlyList<(string NodeId, string PreferredProfileId)> ResolvePreferenceAssignments(IEnumerable<string> seedLines, IEnumerable<ProfileItem> profiles, PrivateDefaultPreferenceManifest manifest)
	{
		if (manifest.Schema != "v2app.private-default-preferences/v1" || manifest.Entries.Count == 0)
		{
			return Array.Empty<(string, string)>();
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (PrivateDefaultPreferenceEntry entry in manifest.Entries)
		{
			string text = entry.Remark.TrimEx();
			string value = entry.PreferredProfileId.TrimEx();
			if (!text.IsNullOrEmpty() && !value.IsNullOrEmpty())
			{
				dictionary[text] = value;
			}
		}
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (string seedLine in seedLines)
		{
			string text2 = seedLine.Trim();
			if (text2.IsNullOrEmpty() || text2.StartsWith('#'))
			{
				continue;
			}
			string msg;
			ProfileItem profileItem = FmtHandler.ResolveConfig(text2, out msg);
			if (profileItem != null && !profileItem.Remarks.IsNullOrEmpty() && dictionary.TryGetValue(profileItem.Remarks, out var value2))
			{
				string shareUri = FmtHandler.GetShareUri(profileItem);
				if (shareUri.IsNotEmpty())
				{
					dictionary2[shareUri] = value2;
				}
			}
		}
		List<(string, string)> list = new List<(string, string)>();
		foreach (ProfileItem profile in profiles)
		{
			if (!profile.IndexId.IsNullOrEmpty())
			{
				string shareUri2 = FmtHandler.GetShareUri(profile);
				if (!shareUri2.IsNullOrEmpty() && dictionary2.TryGetValue(shareUri2, out var value3))
				{
					list.Add((profile.IndexId, value3));
				}
			}
		}
		return list;
	}
}
