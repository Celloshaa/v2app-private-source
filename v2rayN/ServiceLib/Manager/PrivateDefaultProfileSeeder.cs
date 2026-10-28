namespace ServiceLib.Manager;

public sealed record PrivateDefaultPreferenceEntry(string Remark, string PreferredProfileId);

public sealed record PrivateDefaultPreferenceManifest
{
    public string Schema { get; init; } = string.Empty;
    public List<PrivateDefaultPreferenceEntry> Entries { get; init; } = [];
}

public static class PrivateDefaultProfileSeeder
{
    private const string RelativeSeedPath = "defaults/default-imports.txt";
    private const string RelativePreferencePath = "defaults/default-preferences.json";
    private const string MarkerFileName = "v2app-private-defaults-v1.seeded";
    private const string PreferenceSchema = "v2app.private-default-preferences/v1";

    public static async Task<int> SeedIfPresentAsync(Config config)
    {
        var seedPath = Path.Combine(AppContext.BaseDirectory, RelativeSeedPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(seedPath))
        {
            return 0;
        }

        var markerPath = Utils.GetConfigPath(MarkerFileName);
        if (File.Exists(markerPath))
        {
            return 0;
        }

        try
        {
            var seedLines = await File.ReadAllLinesAsync(seedPath);
            var existing = await AppManager.Instance.ProfileItems(string.Empty) ?? [];
            var newLines = SelectMissingSeedLines(seedLines, existing).ToList();

            var imported = 0;
            if (newLines.Count > 0)
            {
                imported = await ConfigHandler.AddBatchServers(
                    config,
                    string.Join(Environment.NewLine, newLines),
                    string.Empty,
                    false);
                if (imported < 0)
                {
                    return imported;
                }
            }

            var preferencesApplied = 0;
            var preferencePath = Path.Combine(
                AppContext.BaseDirectory,
                RelativePreferencePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(preferencePath))
            {
                var manifest = LoadPreferenceManifest(await File.ReadAllTextAsync(preferencePath));
                if (manifest is not null)
                {
                    var currentProfiles = await AppManager.Instance.ProfileItems(string.Empty) ?? [];
                    foreach (var assignment in ResolvePreferenceAssignments(seedLines, currentProfiles, manifest))
                    {
                        var profile = currentProfiles.FirstOrDefault(x => x.IndexId == assignment.NodeId);
                        if (profile is null || !BypassProfileManager.IsCompatible(profile, assignment.PreferredProfileId))
                        {
                            continue;
                        }

                        BypassProfileManager.Instance.SetPreferredProfileId(
                            assignment.NodeId,
                            assignment.PreferredProfileId);
                        preferencesApplied++;
                    }
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(markerPath)!);
            await File.WriteAllTextAsync(
                markerPath,
                JsonSerializer.Serialize(new
                {
                    schema = "v2app.private-defaults/v1",
                    imported,
                    preferencesApplied,
                    completedAtUtc = DateTimeOffset.UtcNow
                }));

            Logging.SaveLog(
                $"Private defaults seed complete imported={imported} preferences={preferencesApplied}");
            return imported;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Private defaults seed failed", ex);
            return -1;
        }
    }

    internal static IReadOnlyList<string> SelectMissingSeedLines(
        IEnumerable<string> lines,
        IEnumerable<ProfileItem> existingProfiles)
    {
        var canonicalExisting = new HashSet<string>(
            existingProfiles
                .Select(FmtHandler.GetShareUri)
                .Where(uri => !uri.IsNullOrEmpty())
                .Select(uri => uri!),
            StringComparer.Ordinal);

        var selected = new List<string>();
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.IsNullOrEmpty() || trimmed.StartsWith('#'))
            {
                continue;
            }

            var candidate = FmtHandler.ResolveConfig(trimmed, out _);
            if (candidate is null)
            {
                continue;
            }

            var canonical = FmtHandler.GetShareUri(candidate);
            if (canonical.IsNullOrEmpty() || !canonicalExisting.Add(canonical!))
            {
                continue;
            }

            selected.Add(trimmed);
        }

        return selected;
    }

    internal static PrivateDefaultPreferenceManifest? LoadPreferenceManifest(string json)
    {
        if (json.IsNullOrEmpty())
        {
            return null;
        }

        try
        {
            var manifest = JsonSerializer.Deserialize<PrivateDefaultPreferenceManifest>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (manifest?.Schema != PreferenceSchema)
            {
                return null;
            }

            return manifest;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static IReadOnlyList<(string NodeId, string PreferredProfileId)> ResolvePreferenceAssignments(
        IEnumerable<string> seedLines,
        IEnumerable<ProfileItem> profiles,
        PrivateDefaultPreferenceManifest manifest)
    {
        if (manifest.Schema != PreferenceSchema || manifest.Entries.Count == 0)
        {
            return [];
        }

        var preferenceByRemark = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in manifest.Entries)
        {
            var remark = entry.Remark.TrimEx();
            var preferredProfileId = entry.PreferredProfileId.TrimEx();
            if (remark.IsNullOrEmpty() || preferredProfileId.IsNullOrEmpty())
            {
                continue;
            }

            preferenceByRemark[remark] = preferredProfileId;
        }

        var preferredByCanonical = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in seedLines)
        {
            var trimmed = line.Trim();
            if (trimmed.IsNullOrEmpty() || trimmed.StartsWith('#'))
            {
                continue;
            }

            var candidate = FmtHandler.ResolveConfig(trimmed, out _);
            if (candidate is null
                || candidate.Remarks.IsNullOrEmpty()
                || !preferenceByRemark.TryGetValue(candidate.Remarks, out var preferredProfileId))
            {
                continue;
            }

            var canonical = FmtHandler.GetShareUri(candidate);
            if (canonical.IsNotEmpty())
            {
                preferredByCanonical[canonical!] = preferredProfileId;
            }
        }

        var assignments = new List<(string NodeId, string PreferredProfileId)>();
        foreach (var profile in profiles)
        {
            if (profile.IndexId.IsNullOrEmpty())
            {
                continue;
            }

            var canonical = FmtHandler.GetShareUri(profile);
            if (canonical.IsNullOrEmpty()
                || !preferredByCanonical.TryGetValue(canonical!, out var preferredProfileId))
            {
                continue;
            }

            assignments.Add((profile.IndexId, preferredProfileId));
        }

        return assignments;
    }
}
