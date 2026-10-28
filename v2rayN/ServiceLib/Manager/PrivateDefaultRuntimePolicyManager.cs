namespace ServiceLib.Manager;

internal static class PrivateDefaultRuntimePolicyManager
{
    private const string RelativeSeedPath = "defaults/default-imports.txt";
    private static readonly Lazy<IReadOnlyDictionary<string, int>> WsEarlyDataByIdentity =
        new(LoadWsEarlyDataPolicies);

    private static readonly IReadOnlyDictionary<string, int> EarlyDataBySeedRemark =
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["03-cdn-ws-domain"] = 2048,
            ["10-true-fronting-ws"] = 2048,
            ["11-cdn-ws-v6-origin"] = 2560
        };

    public static int GetWsEarlyData(ProfileItem node)
        => GetWsEarlyData(node, WsEarlyDataByIdentity.Value);

    internal static int GetWsEarlyData(ProfileItem node, IReadOnlyDictionary<string, int> policies)
    {
        if (!string.Equals(node.GetNetwork(), nameof(ETransport.ws), StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        var identity = GetFunctionalIdentity(node);
        return identity is not null && policies.TryGetValue(identity, out var earlyData)
            ? earlyData
            : 0;
    }

    internal static IReadOnlyDictionary<string, int> BuildWsEarlyDataPolicies(IEnumerable<string> seedLines)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in seedLines)
        {
            var trimmed = line.Trim();
            if (trimmed.IsNullOrEmpty() || trimmed.StartsWith('#'))
            {
                continue;
            }

            var seed = FmtHandler.ResolveConfig(trimmed, out _);
            if (seed is null
                || seed.Remarks.IsNullOrEmpty()
                || !EarlyDataBySeedRemark.TryGetValue(seed.Remarks, out var earlyData)
                || !string.Equals(seed.GetNetwork(), nameof(ETransport.ws), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var identity = GetFunctionalIdentity(seed);
            if (identity is not null)
            {
                result[identity] = earlyData;
            }
        }
        return result;
    }

    internal static string? GetFunctionalIdentity(ProfileItem node)
    {
        var shareUri = FmtHandler.GetShareUri(node);
        if (shareUri.IsNullOrEmpty())
        {
            return null;
        }

        var fragmentIndex = shareUri!.IndexOf('#');
        return fragmentIndex >= 0 ? shareUri[..fragmentIndex] : shareUri;
    }

    private static IReadOnlyDictionary<string, int> LoadWsEarlyDataPolicies()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, RelativeSeedPath.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(path)
                ? BuildWsEarlyDataPolicies(File.ReadLines(path))
                : new Dictionary<string, int>(StringComparer.Ordinal);
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Private default runtime policy load", ex);
            return new Dictionary<string, int>(StringComparer.Ordinal);
        }
    }
}
