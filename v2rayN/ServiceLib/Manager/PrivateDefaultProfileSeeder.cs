using System.Security.Cryptography;
using System.Text;

namespace ServiceLib.Manager;

public sealed record PrivateDefaultPreferenceEntry(string Remark, string PreferredProfileId);

internal sealed record PrivateDefaultsMigrationState
{
    public string Schema { get; init; } = string.Empty;
    public string BundleFingerprint { get; init; } = string.Empty;
    public Dictionary<string, string> AppliedDefaults { get; init; } = new(StringComparer.Ordinal);
    public List<string> ManagedSeedIdentities { get; init; } = [];
    public DateTimeOffset CompletedAtUtc { get; init; }
}

public sealed record PrivateDefaultPreferenceManifest
{
    public string Schema { get; init; } = string.Empty;
    public List<PrivateDefaultPreferenceEntry> Entries { get; init; } = [];
}

public static class PrivateDefaultProfileSeeder
{
    private const string RelativeSeedPath = "defaults/default-imports.txt";
    private const string RelativePreferencePath = "defaults/default-preferences.json";
    private const string LegacyMarkerFileName = "v2app-private-defaults-v1.seeded";
    private const string MigrationStateFileName = "v2app-private-defaults-state.json";
    private const string PreferenceSchema = "v2app.private-default-preferences/v1";
    private const string MigrationSchema = "v2app.private-defaults-state/v2";

    public static async Task<int> SeedIfPresentAsync(Config config)
    {
        var seedPath = Path.Combine(AppContext.BaseDirectory, RelativeSeedPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(seedPath))
        {
            return 0;
        }

        try
        {
            var seedText = await File.ReadAllTextAsync(seedPath);
            var preferencePath = Path.Combine(
                AppContext.BaseDirectory,
                RelativePreferencePath.Replace('/', Path.DirectorySeparatorChar));
            var preferenceText = File.Exists(preferencePath)
                ? await File.ReadAllTextAsync(preferencePath)
                : string.Empty;
            var bundleFingerprint = ComputeBundleFingerprint(seedText, preferenceText);
            var statePath = Utils.GetConfigPath(MigrationStateFileName);
            var previousState = LoadMigrationState(statePath);
            if (previousState?.BundleFingerprint == bundleFingerprint)
            {
                return 0;
            }

            var seedLines = seedText.Split(["\r\n", "\n"], StringSplitOptions.None);
            var currentSeedIdentities = GetSeedIdentities(seedLines);
            var legacyMarkerExists = File.Exists(Utils.GetConfigPath(LegacyMarkerFileName));
            var previouslyManaged = previousState?.ManagedSeedIdentities.ToHashSet(StringComparer.Ordinal)
                ?? (legacyMarkerExists ? currentSeedIdentities.ToHashSet(StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal));

            var existing = await AppManager.Instance.ProfileItems(string.Empty) ?? [];
            var newLines = SelectMissingSeedLines(seedLines, existing, previouslyManaged).ToList();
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
            var appliedDefaults = new Dictionary<string, string>(StringComparer.Ordinal);
            var manifest = LoadPreferenceManifest(preferenceText);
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

                    appliedDefaults[assignment.NodeId] = assignment.PreferredProfileId;
                    var hasStoredChoice = BypassProfileManager.Instance.TryGetStoredPreferredProfileId(
                        assignment.NodeId,
                        out var currentStoredChoice);
                    var currentChoice = hasStoredChoice
                        ? currentStoredChoice
                        : BypassProfileManager.DirectProfileId;

                    var shouldApply = ShouldApplyPreferenceMigration(
                        assignment.NodeId,
                        currentChoice,
                        hasStoredChoice,
                        legacyMarkerExists,
                        previousState);

                    if (shouldApply)
                    {
                        BypassProfileManager.Instance.SetPreferredProfileId(
                            assignment.NodeId,
                            assignment.PreferredProfileId);
                        preferencesApplied++;
                    }
                }
            }

            var state = new PrivateDefaultsMigrationState
            {
                Schema = MigrationSchema,
                BundleFingerprint = bundleFingerprint,
                AppliedDefaults = appliedDefaults,
                ManagedSeedIdentities = currentSeedIdentities.ToList(),
                CompletedAtUtc = DateTimeOffset.UtcNow
            };
            DurableStateFile.WriteAllTextAtomic(
                statePath,
                JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));

            Logging.SaveLog(
                $"Private defaults migration complete imported={imported} preferences={preferencesApplied} fingerprint={bundleFingerprint[..12]}");
            return imported;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Private defaults migration failed", ex);
            return -1;
        }
    }

    internal static bool ShouldApplyPreferenceMigration(
        string nodeId,
        string currentChoice,
        bool hasStoredChoice,
        bool legacyMarkerExists,
        PrivateDefaultsMigrationState? previousState)
    {
        if (previousState is not null)
        {
            // Only advance an app default when the current value still equals the previous app
            // default. A different value is a user override and must survive the migration.
            return previousState.AppliedDefaults.TryGetValue(nodeId, out var oldDefault)
                ? string.Equals(currentChoice, oldDefault, StringComparison.Ordinal)
                : !hasStoredChoice;
        }

        // A legacy v1 marker has no provenance that can distinguish old defaults from user edits.
        // Adopt the existing state without rewriting it; v2 state makes future updates decidable.
        return !legacyMarkerExists && !hasStoredChoice;
    }

    internal static string ComputeBundleFingerprint(string seedText, string preferenceText)
    {
        var bytes = Encoding.UTF8.GetBytes(seedText + "\n--v2app-preferences--\n" + preferenceText);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    internal static PrivateDefaultsMigrationState? LoadMigrationState(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }
        try
        {
            var state = JsonSerializer.Deserialize<PrivateDefaultsMigrationState>(File.ReadAllText(path));
            return state?.Schema == MigrationSchema ? state : null;
        }
        catch (Exception ex)
        {
            var preserved = DurableStateFile.PreserveCorruptCopy(path);
            Logging.SaveLog($"Private defaults migration state corrupt; preserved at {preserved ?? "(copy failed)"}", ex);
            return null;
        }
    }

    internal static IReadOnlyList<string> GetSeedIdentities(IEnumerable<string> lines)
        => lines
            .Select(line => line.Trim())
            .Where(line => line.IsNotEmpty() && !line.StartsWith('#'))
            .Select(line => FmtHandler.ResolveConfig(line, out _))
            .Where(profile => profile is not null)
            .Select(profile => PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(profile!))
            .Where(identity => identity.IsNotEmpty())
            .Select(identity => identity!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    internal static IReadOnlyList<string> SelectMissingSeedLines(
        IEnumerable<string> lines,
        IEnumerable<ProfileItem> existingProfiles,
        ISet<string>? previouslyManagedSeedIdentities = null)
    {
        var canonicalExisting = new HashSet<string>(
            existingProfiles
                .Select(PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity)
                .Where(identity => identity.IsNotEmpty())
                .Select(identity => identity!),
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

            var canonical = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(candidate);
            if (canonical.IsNullOrEmpty()
                || canonicalExisting.Contains(canonical!)
                || previouslyManagedSeedIdentities?.Contains(canonical!) == true)
            {
                continue;
            }

            canonicalExisting.Add(canonical!);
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

            var canonical = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(candidate);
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

            var canonical = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(profile);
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
