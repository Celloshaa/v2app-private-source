using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;

namespace ServiceLib.Manager;

public sealed class BypassProfileManager
{
	public const string DirectProfileId = "builtin:direct:v1";

	public const string ZapretTlsGenericProfileId = "builtin:zapret2:tls-generic:v1";

	public const string ZapretTlsWsProfileId = "builtin:zapret2:tls-ws:v1";

	private const string PreferenceFileName = "bypass-profile-preferences.json";

	private static readonly Lazy<BypassProfileManager> _instance = new Lazy<BypassProfileManager>(() => new BypassProfileManager());

	private readonly object _sync = new object();

	private Dictionary<string, string>? _preferences;

	public static BypassProfileManager Instance => _instance.Value;

	private BypassProfileManager()
	{
	}

	public IReadOnlyList<ComboItem> GetCompatibleProfiles(ProfileItem node)
	{
		List<ComboItem> list = new List<ComboItem>
		{
			new ComboItem
			{
				ID = "builtin:direct:v1",
				Text = "Direct"
			}
		};
		if (!Utils.IsWindows() || !IsPhase1ZapretEligibleNode(node))
		{
			return list;
		}
		foreach (Zapret2ProfileDefinition allProfile in Zapret2ProfileManager.Instance.GetAllProfiles())
		{
			if (IsCompatible(node, allProfile))
			{
				list.Add(new ComboItem
				{
					ID = allProfile.Id,
					Text = allProfile.Name
				});
			}
		}
		return list;
	}

	public string GetPreferredProfileId(string nodeId)
	{
		if (nodeId.IsNullOrEmpty())
		{
			return "builtin:direct:v1";
		}
		lock (_sync)
		{
			EnsureLoaded();
			string value;
			return (_preferences.TryGetValue(nodeId, out value) && !value.IsNullOrEmpty()) ? value : "builtin:direct:v1";
		}
	}

	public string GetEffectiveProfileId(ProfileItem node)
	{
		return GetPreferredProfileId(node.IndexId);
	}

	public static string GetDisplayName(string profileId)
	{
		if (profileId == "builtin:direct:v1")
		{
			return "Direct";
		}
		if (!Zapret2ProfileManager.Instance.TryGetProfile(profileId, out Zapret2ProfileDefinition profile))
		{
			return "Unknown bypass profile";
		}
		return profile.Name;
	}

	public void SetPreferredProfileId(string nodeId, string profileId)
	{
		if (nodeId.IsNullOrEmpty())
		{
			return;
		}
		lock (_sync)
		{
			EnsureLoaded();
			if (profileId == "builtin:direct:v1")
			{
				_preferences.Remove(nodeId);
			}
			else
			{
				_preferences[nodeId] = profileId;
			}
			Save();
		}
	}

	public void ClearPreferredProfileId(string nodeId)
	{
		SetPreferredProfileId(nodeId, "builtin:direct:v1");
	}

	public static bool IsZapret2Profile(string profileId)
	{
		if ((!(profileId == "builtin:zapret2:tls-generic:v1") && !(profileId == "builtin:zapret2:tls-ws:v1")) || 1 == 0)
		{
			return profileId.StartsWith("custom:zapret2:", StringComparison.Ordinal);
		}
		return true;
	}

	public static bool IsCompatible(ProfileItem node, string profileId)
	{
		if (profileId == "builtin:direct:v1")
		{
			return true;
		}
		if (Zapret2ProfileManager.Instance.TryGetProfile(profileId, out Zapret2ProfileDefinition profile))
		{
			return IsCompatible(node, profile);
		}
		return false;
	}

	public static bool IsCompatible(ProfileItem node, Zapret2ProfileDefinition profile)
	{
		if (Utils.IsWindows())
		{
			return IsPhase1ZapretEligibleNode(node);
		}
		return false;
	}

	public static bool IsPhase1ZapretEligibleNode(ProfileItem node)
	{
		bool flag = node.ConfigType == EConfigType.SlipNet;
		if (!flag)
		{
			int port = node.Port;
			bool flag2 = ((port <= 0 || port >= 65536) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return false;
		}
		switch (node.GetNetwork())
		{
		case "raw":
		case "ws":
		case "xhttp":
		case "grpc":
		case "httpupgrade":
		case "http":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return false;
		}
		if (!string.Equals(node.StreamSecurity, "tls", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(node.StreamSecurity, "reality", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private void EnsureLoaded()
	{
		if (_preferences != null)
		{
			return;
		}
		string configPath = Utils.GetConfigPath("bypass-profile-preferences.json");
		if (!File.Exists(configPath))
		{
			_preferences = new Dictionary<string, string>(StringComparer.Ordinal);
			return;
		}
		try
		{
			_preferences = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(configPath)) ?? new Dictionary<string, string>(StringComparer.Ordinal);
		}
		catch (Exception ex)
		{
			Logging.SaveLog("BypassProfileManager load", ex);
			_preferences = new Dictionary<string, string>(StringComparer.Ordinal);
		}
	}

	private void Save()
	{
		string configPath = Utils.GetConfigPath("bypass-profile-preferences.json");
		string contents = JsonSerializer.Serialize(_preferences, new JsonSerializerOptions
		{
			WriteIndented = true
		});
		File.WriteAllText(configPath, contents);
	}
}
