namespace ServiceLib.Manager;

public sealed class Zapret2ProfileManager
{
    public const string CustomProfilePrefix = "custom:zapret2:";
    private const string FileName = "zapret2-custom-profiles.json";
    private static readonly Regex TokenRegex = new("^[A-Za-z0-9_.-]+$", RegexOptions.CultureInvariant);
    private static readonly Regex PositionsRegex = new("^[A-Za-z0-9,+\\-]+$", RegexOptions.CultureInvariant);
    private static readonly Lazy<Zapret2ProfileManager> _instance = new(() => new());

    private readonly object _sync = new();
    private readonly string? _storagePath;
    private List<Zapret2ProfileDefinition>? _customProfiles;

    public static Zapret2ProfileManager Instance => _instance.Value;

    public Zapret2ProfileManager(string? storagePath = null)
    {
        _storagePath = storagePath;
    }

    public IReadOnlyList<Zapret2ProfileDefinition> GetAllProfiles()
    {
        lock (_sync)
        {
            EnsureLoaded();
            return [.. GetBuiltInProfiles().Select(x => x.Clone()), .. _customProfiles!.Select(x => x.Clone())];
        }
    }

    public IReadOnlyList<Zapret2ProfileDefinition> GetCustomProfiles()
    {
        lock (_sync)
        {
            EnsureLoaded();
            return _customProfiles!.Select(x => x.Clone()).ToList();
        }
    }

    public bool TryGetProfile(string profileId, out Zapret2ProfileDefinition profile)
    {
        profile = new();
        if (profileId.IsNullOrEmpty())
        {
            return false;
        }

        var builtIn = GetBuiltInProfiles().FirstOrDefault(x => x.Id == profileId);
        if (builtIn is not null)
        {
            profile = builtIn.Clone();
            return true;
        }

        lock (_sync)
        {
            EnsureLoaded();
            var custom = _customProfiles!.FirstOrDefault(x => x.Id == profileId);
            if (custom is null)
            {
                return false;
            }

            profile = custom.Clone();
            return true;
        }
    }

    public Zapret2ProfileValidationResult Validate(Zapret2ProfileDefinition profile)
    {
        if (profile.Name.IsNullOrEmpty() || profile.Name.Trim().Length > 80)
        {
            return new(false, "Profile name is required and must be 80 characters or fewer.");
        }

        if (!TokenRegex.IsMatch(profile.Payload))
        {
            return new(false, "Payload must use a Zapret2 token such as tls_client_hello.");
        }

        if (!TokenRegex.IsMatch(profile.L7))
        {
            return new(false, "L7 must use a Zapret2 token such as tls.");
        }

        if (!PositionsRegex.IsMatch(profile.Positions))
        {
            return new(false, "Position must be a comma-separated Zapret2 position expression such as 0,midsld.");
        }

        if (profile.Repeats is < 1 or > 1000)
        {
            return new(false, "Repeats must be between 1 and 1000.");
        }

        if (profile.IpId is not ("rnd" or "seq" or "zero"))
        {
            return new(false, "IP ID must be rnd, seq, or zero.");
        }

        if (profile.PortMode is not ("node" or "fixed"))
        {
            return new(false, "Port mode must be node or fixed.");
        }

        if (profile.PortMode == "fixed" && profile.FixedPort is <= 0 or >= 65536)
        {
            return new(false, "Fixed port must be between 1 and 65535.");
        }

        if (profile.AddressFamily is not ("ipv4" or "ipv6" or "dual"))
        {
            return new(false, "Address family must be ipv4, ipv6, or dual.");
        }

        if (profile.DestinationScope is not ("node" or "all"))
        {
            return new(false, "Destination scope must be node or all.");
        }


        if (profile.LuaDesync.Count > 16)
        {
            return new(false, "Lua desync chain may contain at most 16 ordered operations.");
        }
        foreach (var expression in profile.LuaDesync)
        {
            if (!Zapret2LuaDesyncPolicy.TryValidate(expression, out var luaError))
            {
                return new(false, luaError);
            }
        }

        if (profile.InterfaceName?.Length > 128)
        {
            return new(false, "Interface name is too long.");
        }

        return new(true, "OK");
    }

    public Zapret2ProfileDefinition SaveCustomProfile(Zapret2ProfileDefinition profile)
    {
        var copy = profile.Clone();
        copy.IsBuiltIn = false;
        copy.Name = copy.Name.Trim();
        copy.Payload = copy.Payload.Trim();
        copy.L7 = copy.L7.Trim();
        copy.Positions = copy.Positions.Trim();
        copy.InterfaceName = copy.InterfaceName?.Trim() ?? string.Empty;
        copy.LuaDesync = copy.LuaDesync
            .Select(value => value.Trim())
            .Where(value => value.IsNotEmpty())
            .ToList();

        if (copy.Id.IsNullOrEmpty())
        {
            copy.Id = $"{CustomProfilePrefix}{Guid.NewGuid():N}";
        }

        if (!copy.Id.StartsWith(CustomProfilePrefix, StringComparison.Ordinal))
        {
            throw new InvalidDataException("Custom Zapret2 profile ID is invalid.");
        }

        var validation = Validate(copy);
        if (!validation.Success)
        {
            throw new InvalidDataException(validation.Message);
        }

        lock (_sync)
        {
            EnsureLoaded();
            var index = _customProfiles!.FindIndex(x => x.Id == copy.Id);
            if (index >= 0)
            {
                _customProfiles[index] = copy;
            }
            else
            {
                _customProfiles.Add(copy);
            }

            Save();
        }

        return copy.Clone();
    }

    public bool DeleteCustomProfile(string profileId)
    {
        if (!profileId.StartsWith(CustomProfilePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        lock (_sync)
        {
            EnsureLoaded();
            var removed = _customProfiles!.RemoveAll(x => x.Id == profileId) > 0;
            if (removed)
            {
                Save();
            }

            return removed;
        }
    }

    public string ExportProfile(string profileId)
    {
        if (!TryGetProfile(profileId, out var profile) || profile.IsBuiltIn)
        {
            throw new InvalidDataException("Only custom Zapret2 profiles can be exported.");
        }

        return JsonSerializer.Serialize(
            new Zapret2ProfileExport { Profile = profile },
            new JsonSerializerOptions { WriteIndented = true });
    }

    public Zapret2ProfileDefinition ImportProfile(string json)
    {
        var wrapper = JsonSerializer.Deserialize<Zapret2ProfileExport>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Invalid Zapret2 profile JSON.");

        if (wrapper.Schema is not ("v2app.zapret2-profile/v1" or "v2app.zapret2-profile/v2"))
        {
            throw new InvalidDataException("Unsupported Zapret2 profile schema.");
        }

        var profile = wrapper.Profile ?? throw new InvalidDataException("Zapret2 profile payload is missing.");
        profile.IsBuiltIn = false;
        if (profile.Id.IsNullOrEmpty() || !profile.Id.StartsWith(CustomProfilePrefix, StringComparison.Ordinal))
        {
            profile.Id = $"{CustomProfilePrefix}{Guid.NewGuid():N}";
        }

        return SaveCustomProfile(profile);
    }

    public static IReadOnlyList<Zapret2ProfileDefinition> GetBuiltInProfiles()
    {
        return
        [
            new()
            {
                Id = BypassProfileManager.ZapretTlsGenericProfileId,
                Name = "Zapret2 · tcpseg r260 (generic)",
                IsBuiltIn = true,
                Payload = "tls_client_hello",
                L7 = "tls",
                Positions = "0,midsld",
                Repeats = 260,
                IpId = "rnd",
                PortMode = "node",
                AddressFamily = "ipv4",
                DestinationScope = "node"
            },
            new()
            {
                Id = BypassProfileManager.ZapretTlsWsProfileId,
                Name = "Zapret2 · tcpseg pos 0,1 r260",
                IsBuiltIn = true,
                Payload = "tls_client_hello",
                L7 = "tls",
                Positions = "0,1",
                Repeats = 260,
                IpId = "rnd",
                PortMode = "node",
                AddressFamily = "ipv4",
                DestinationScope = "node"
            }
        ];
    }

    private void EnsureLoaded()
    {
        if (_customProfiles is not null)
        {
            return;
        }

        var path = GetStoragePath();
        if (!File.Exists(path))
        {
            _customProfiles = [];
            return;
        }

        try
        {
            _customProfiles = JsonSerializer.Deserialize<List<Zapret2ProfileDefinition>>(File.ReadAllText(path)) ?? [];
            _customProfiles = _customProfiles
                .Where(x => x.Id.StartsWith(CustomProfilePrefix, StringComparison.Ordinal) && Validate(x).Success)
                .Select(x =>
                {
                    x.IsBuiltIn = false;
                    return x;
                })
                .ToList();
        }
        catch (Exception ex)
        {
            var preserved = DurableStateFile.PreserveCorruptCopy(path);
            Logging.SaveLog($"Zapret2ProfileManager load failed; corrupt state preserved at {preserved ?? "(copy failed)"}", ex);
            _customProfiles = [];
        }
    }

    private void Save()
    {
        var path = GetStoragePath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        DurableStateFile.WriteAllTextAtomic(
            path,
            JsonSerializer.Serialize(_customProfiles, new JsonSerializerOptions { WriteIndented = true }));
    }

    private string GetStoragePath() => _storagePath ?? Utils.GetConfigPath(FileName);
}
