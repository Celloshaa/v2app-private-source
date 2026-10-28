namespace ServiceLib.Manager;

public sealed class BypassAutoTestManager
{
    private static readonly Lazy<BypassAutoTestManager> _instance = new(() => new());
    public static BypassAutoTestManager Instance => _instance.Value;

    private BypassAutoTestManager()
    {
    }

    public static IReadOnlyList<string> BuildCandidateIds(ProfileItem node, IEnumerable<string> selectedProfileIds)
    {
        var result = new List<string> { BypassProfileManager.DirectProfileId };
        if (!BypassProfileManager.IsPhase1ZapretEligibleNode(node))
        {
            return result;
        }

        foreach (var profileId in selectedProfileIds
                     .Where(x => !x.IsNullOrEmpty() && x != BypassProfileManager.DirectProfileId)
                     .Distinct(StringComparer.Ordinal))
        {
            // Candidate planning is pure/platform-independent. Runtime availability is checked by
            // the isolated W2 runner, not by imposing an artificial selection cap here.
            if (Zapret2ProfileManager.Instance.TryGetProfile(profileId, out _))
            {
                result.Add(profileId);
            }
        }

        return result;
    }

    public async Task<BypassAutoTestRunResult> RunAsync(
        ProfileItem node,
        IEnumerable<string> selectedProfileIds,
        CancellationToken cancellationToken)
    {
        var candidateIds = BuildCandidateIds(node, selectedProfileIds);
        var wasRunning = CoreManager.Instance.IsRunning;
        var tasks = new List<Task<BypassTestResult>>();

        tasks.Add(RunDirectAsync(node, cancellationToken));

        var zapretProfiles = candidateIds
            .Where(BypassProfileManager.IsZapret2Profile)
            .Select(id => Zapret2ProfileManager.Instance.TryGetProfile(id, out var profile) ? profile : null)
            .Where(profile => profile is not null)
            .Select(profile => profile!)
            .ToList();

        Task<IReadOnlyList<BypassTestResult>>? zapretTask = zapretProfiles.Count == 0
            ? null
            : RunZapretProfilesAsync(node, zapretProfiles, cancellationToken);

        var results = new List<BypassTestResult> { await tasks[0] };
        if (zapretTask is not null)
        {
            results.AddRange(await zapretTask);
        }

        return new BypassAutoTestRunResult(
            results,
            wasRunning,
            $"Testing finished: {results.Count} candidates accounted for with no selection/total budget. "
            + (wasRunning
                ? "The existing active connection was preserved without stop/restart."
                : "No user connection was running, so no restoration was required."));
    }

    private static async Task<BypassTestResult> RunDirectAsync(ProfileItem node, CancellationToken cancellationToken)
    {
        var desiredRouteOnly = AppManager.Instance.Config.Inbound.FirstOrDefault()?.RouteOnly == true;
        var desiredIpv6 = AppManager.Instance.Config.TunModeItem.EnableIPv6Address;
        var direct = ConnectionLabManager.BuildPhase1Strategies(node)
            .Where(x => x.IsDirect)
            .OrderBy(x => x.RouteOnly == desiredRouteOnly && x.EnableIPv6Address == desiredIpv6 ? 0 : 1)
            .FirstOrDefault();
        if (direct is null)
        {
            return new(
                BypassProfileManager.DirectProfileId,
                "Direct",
                BypassTestStatus.Error,
                0,
                "No isolated Direct condition is available for this configuration.");
        }

        var result = await ConnectionLabManager.Instance.RunPairAsync(
            node,
            direct.StrategyId,
            cancellationToken);
        return new(
            BypassProfileManager.DirectProfileId,
            "Direct",
            result.Status,
            result.ElapsedMs,
            result.Evidence);
    }

    private static async Task<IReadOnlyList<BypassTestResult>> RunZapretProfilesAsync(
        ProfileItem node,
        IReadOnlyList<Zapret2ProfileDefinition> profiles,
        CancellationToken cancellationToken)
    {
        try
        {
            var strategies = profiles.Select(Zapret2OptimizationCatalog.FromProfile).ToList();
            var run = await Zapret2OptimizationManager.Instance.RunStrategiesAsync(
                node,
                strategies,
                repetitions: 1,
                cancellationToken);
            return run.Results.Select(result => new BypassTestResult(
                    result.StrategyId,
                    result.StrategyName,
                    !result.Supported
                        ? BypassTestStatus.Error
                        : result.Successes > 0 ? BypassTestStatus.Pass : BypassTestStatus.Fail,
                    (long)Math.Round(result.MedianTtfbMs),
                    result.Evidence))
                .ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (PlatformNotSupportedException ex)
        {
            return profiles.Select(profile => new BypassTestResult(
                    profile.Id,
                    profile.Name,
                    BypassTestStatus.Error,
                    0,
                    ex.Message))
                .ToList();
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Bypass Auto Test W2", ex);
            return profiles.Select(profile => new BypassTestResult(
                    profile.Id,
                    profile.Name,
                    BypassTestStatus.Error,
                    0,
                    $"Isolated W2 harness error ({ex.GetType().Name})."))
                .ToList();
        }
    }

    internal static async Task<bool> ProbeUsableEgressAsync(CancellationToken cancellationToken)
    {
        var port = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
        var handler = new HttpClientHandler
        {
            Proxy = new WebProxy($"socks5://{Global.Loopback}:{port}"),
            UseProxy = true,
            AllowAutoRedirect = false
        };

        using (handler)
        using (var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan })
        using (var request = new HttpRequestMessage(HttpMethod.Get, "https://www.cloudflare.com/cdn-cgi/trace"))
        using (var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
        {
            return (int)response.StatusCode is >= 200 and < 300;
        }
    }
}
