namespace ServiceLib.Manager;

public sealed class BypassProfileManager
{
    public const string DirectProfileId = "builtin:direct:v1";
    public const string ZapretTlsGenericProfileId = "builtin:zapret2:tls-generic:v1";
    public const string ZapretTlsWsProfileId = "builtin:zapret2:tls-ws:v1";

    private const string PreferenceFileName = "bypass-profile-preferences.json";
    private static readonly Lazy<BypassProfileManager> _instance = new(() => new());
    private readonly object _sync = new();
    private Dictionary<string, string>? _preferences;

    public static BypassProfileManager Instance => _instance.Value;

    private BypassProfileManager()
    {
    }

    public IReadOnlyList<ComboItem> GetCompatibleProfiles(ProfileItem node)
    {
        var items = new List<ComboItem>
        {
            new() { ID = DirectProfileId, Text = "Direct" }
        };

        if (!Utils.IsWindows() || !IsPhase1ZapretEligibleNode(node))
        {
            return items;
        }

        foreach (var profile in Zapret2ProfileManager.Instance.GetAllProfiles())
        {
            if (IsCompatible(node, profile))
            {
                items.Add(new ComboItem { ID = profile.Id, Text = profile.Name });
            }
        }

        return items;
    }

    public string GetPreferredProfileId(string nodeId)
    {
        if (nodeId.IsNullOrEmpty())
        {
            return DirectProfileId;
        }

        lock (_sync)
        {
            EnsureLoaded();
            return _preferences!.TryGetValue(nodeId, out var profileId) && !profileId.IsNullOrEmpty()
                ? profileId
                : DirectProfileId;
        }
    }

    public string GetEffectiveProfileId(ProfileItem node)
    {
        return GetPreferredProfileId(node.IndexId);
    }

    public static string GetDisplayName(string profileId)
    {
        if (profileId == DirectProfileId)
        {
            return "Direct";
        }

        return Zapret2ProfileManager.Instance.TryGetProfile(profileId, out var profile)
            ? profile.Name
            : "Unknown bypass profile";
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
            // Persist Direct explicitly too. Absence now means "no user/app preference has ever
            // been recorded", which lets versioned default migrations distinguish a real Direct
            // choice from an uninitialized node.
            _preferences![nodeId] = profileId;
            Save();
        }
    }


    internal bool TryGetStoredPreferredProfileId(string nodeId, out string profileId)
    {
        profileId = string.Empty;
        if (nodeId.IsNullOrEmpty())
        {
            return false;
        }

        lock (_sync)
        {
            EnsureLoaded();
            return _preferences!.TryGetValue(nodeId, out profileId!) && profileId.IsNotEmpty();
        }
    }

    public void ClearPreferredProfileId(string nodeId)
    {
        SetPreferredProfileId(nodeId, DirectProfileId);
    }

    public static bool IsZapret2Profile(string profileId)
    {
        return profileId is ZapretTlsGenericProfileId or ZapretTlsWsProfileId
            || profileId.StartsWith(Zapret2ProfileManager.CustomProfilePrefix, StringComparison.Ordinal);
    }

    public static bool IsCompatible(ProfileItem node, string profileId)
    {
        if (profileId == DirectProfileId)
        {
            return true;
        }

        return Zapret2ProfileManager.Instance.TryGetProfile(profileId, out var profile)
            && IsCompatible(node, profile);
    }

    public static bool IsCompatible(ProfileItem node, Zapret2ProfileDefinition profile)
    {
        return Utils.IsWindows() && IsPhase1ZapretEligibleNode(node);
    }

    public static bool IsPhase1ZapretEligibleNode(ProfileItem node)
    {
        if (node.ConfigType == EConfigType.SlipNet || node.Port is <= 0 or >= 65536)
        {
            return false;
        }

        var network = node.GetNetwork();
        var tcpLike = network is nameof(ETransport.raw)
            or nameof(ETransport.ws)
            or nameof(ETransport.xhttp)
            or nameof(ETransport.grpc)
            or nameof(ETransport.httpupgrade)
            or nameof(ETransport.http);
        if (!tcpLike)
        {
            return false;
        }

        return string.Equals(node.StreamSecurity, Global.StreamSecurity, StringComparison.OrdinalIgnoreCase)
            || string.Equals(node.StreamSecurity, Global.StreamSecurityReality, StringComparison.OrdinalIgnoreCase);
    }

    private void EnsureLoaded()
    {
        if (_preferences is not null)
        {
            return;
        }

        var path = Utils.GetConfigPath(PreferenceFileName);
        if (!File.Exists(path))
        {
            _preferences = new(StringComparer.Ordinal);
            return;
        }

        try
        {
            _preferences = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))
                ?? new(StringComparer.Ordinal);
        }
        catch (Exception ex)
        {
            var preserved = DurableStateFile.PreserveCorruptCopy(path);
            Logging.SaveLog($"BypassProfileManager load failed; corrupt state preserved at {preserved ?? "(copy failed)"}", ex);
            _preferences = new(StringComparer.Ordinal);
        }
    }

    private void Save()
    {
        var path = Utils.GetConfigPath(PreferenceFileName);
        var json = JsonSerializer.Serialize(_preferences, new JsonSerializerOptions { WriteIndented = true });
        DurableStateFile.WriteAllTextAtomic(path, json);
    }
}
