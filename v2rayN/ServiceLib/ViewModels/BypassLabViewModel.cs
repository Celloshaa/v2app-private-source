namespace ServiceLib.ViewModels;

public partial class BypassLabViewModel : MyReactiveObject
{
    private CancellationTokenSource? _testCts;
    private List<ProfileItem> _connectionNodeItems = [];

    public BulkObservableCollection<ConnectionLabNodeItem> ConnectionNodes { get; } = [];
    public BulkObservableCollection<Zapret2ProfileDefinition> Profiles { get; } = [];
    public BulkObservableCollection<BypassTestCandidateItem> Candidates { get; } = [];
    public BulkObservableCollection<BypassTestResult> Results { get; } = [];
    public BulkObservableCollection<string> InterfaceNames { get; } = [];

    [Reactive]
    public partial Zapret2ProfileDefinition? SelectedProfile { get; set; }

    [Reactive]
    public partial BypassTestResult? SelectedResult { get; set; }

    [Reactive]
    public partial string CurrentNodeLabel { get; set; } = "No active node";

    [Reactive]
    public partial string PreferredLabel { get; set; } = "Preferred: Direct";

    [Reactive]
    public partial string StatusText { get; set; } = "Ready";

    [Reactive]
    public partial bool IsTesting { get; set; }

    public ProfileItem? CurrentNode { get; private set; }

    public BypassLabViewModel()
    {
        _config = AppManager.Instance.Config;
        InterfaceNames.Add(string.Empty);
        foreach (var name in NetworkInterface.GetAllNetworkInterfaces()
                     .Where(x => x.OperationalStatus != OperationalStatus.NotPresent)
                     .Select(x => x.Name)
                     .Where(x => !x.IsNullOrEmpty())
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            InterfaceNames.Add(name);
        }
    }

    public async Task InitializeAsync()
    {
        await RefreshActiveRouteAsync();

        RefreshProfiles();
        RefreshCandidates();
        RefreshPreferred();
        await RefreshConnectionMatrixAsync();
    }

    public async Task RefreshConnectionMatrixAsync()
    {
        _connectionNodeItems = await AppManager.Instance.ProfileItems(string.Empty) ?? [];
        ConnectionNodes.ReplaceRange(ConnectionLabManager.Instance.BuildMatrix(_connectionNodeItems));
        await RefreshActiveRouteAsync();
    }

    private async Task RefreshActiveRouteAsync()
    {
        CurrentNode = await ConfigHandler.GetDefaultServer(_config);
        if (CurrentNode is null)
        {
            CurrentNodeLabel = "Active route: none";
            PreferredLabel = "No configuration selected";
            return;
        }

        string condition;
        if (CurrentNode.ConfigType == EConfigType.SlipNet)
        {
            condition = "SlipNet · Native";
        }
        else
        {
            var profileId = BypassProfileManager.Instance.GetPreferredProfileId(CurrentNode.IndexId);
            if (profileId == BypassProfileManager.DirectProfileId)
            {
                var routeOnly = _config.Inbound.FirstOrDefault()?.RouteOnly == true;
                var ipv6 = _config.TunModeItem.EnableIPv6Address;
                condition = $"Direct · IPv6 {(ipv6 ? "on" : "off")} · {(routeOnly ? "Route-only" : "Normal")}";
            }
            else
            {
                condition = BypassProfileManager.GetDisplayName(profileId);
            }
        }

        var state = CoreManager.Instance.IsRunning ? "Connected" : "Selected · stopped";
        CurrentNodeLabel = $"{state}: {CurrentNode.Remarks} → {condition}";
        PreferredLabel = $"Current condition: {condition}";
    }

    public async Task<ConnectionLabRunResult> RunAllConnectionsAsync()
    {
        _testCts?.Dispose();
        _testCts = new CancellationTokenSource();
        IsTesting = true;
        StatusText = "Testing every config × every connection condition · fast real-ping probe (up to 5 seconds) · full cleanup between pairs";
        try
        {
            var run = await ConnectionLabManager.Instance.RunAllAsync(_connectionNodeItems, _testCts.Token);
            StatusText = run.Summary;
            return run;
        }
        catch (OperationCanceledException)
        {
            StatusText = "Test cancelled. Cleanup completed and the previous connection was restored when possible.";
            return new ConnectionLabRunResult([], false, StatusText);
        }
        finally
        {
            IsTesting = false;
            await RefreshConnectionMatrixAsync();
        }
    }

    public async Task<ConnectionLabRunResult> RunConfigConnectionsAsync(string nodeId)
    {
        var node = _connectionNodeItems.FirstOrDefault(x => x.IndexId == nodeId)
            ?? throw new InvalidOperationException("Configuration no longer exists.");

        _testCts?.Dispose();
        _testCts = new CancellationTokenSource();
        IsTesting = true;
        StatusText = $"Testing all Phase 1 conditions for {node.Remarks}.";
        try
        {
            var run = await ConnectionLabManager.Instance.RunNodeAsync(node, _testCts.Token);
            StatusText = run.Summary;
            return run;
        }
        catch (OperationCanceledException)
        {
            StatusText = "Test cancelled. Cleanup completed and the previous connection was restored when possible.";
            return new ConnectionLabRunResult([], false, StatusText);
        }
        finally
        {
            IsTesting = false;
            await RefreshConnectionMatrixAsync();
        }
    }

    public async Task UseConnectionAsync(string nodeId, string strategyId)
    {
        var result = await ConnectionLabManager.Instance.ConnectPairAsync(nodeId, strategyId);
        StatusText = result.Message;
        await RefreshConnectionMatrixAsync();
    }

    public async Task ConnectBestAsync()
    {
        var result = await ConnectionLabManager.Instance.ConnectBestAsync();
        StatusText = result.Message;
        await RefreshConnectionMatrixAsync();
    }

    public async Task StopConnectionAsync()
    {
        await ConnectionLabManager.Instance.StopAsync();
        StatusText = "Connection stopped. V2App-owned helpers were cleaned up.";
        await RefreshConnectionMatrixAsync();
    }

    public void RefreshProfiles(string? selectId = null)
    {
        selectId ??= SelectedProfile?.Id;
        var profiles = new List<Zapret2ProfileDefinition>
        {
            new()
            {
                Id = BypassProfileManager.DirectProfileId,
                Name = "Direct",
                IsBuiltIn = true,
                Payload = "-",
                L7 = "-",
                Positions = "-",
                Repeats = 0,
                IpId = "-",
                PortMode = "node",
                AddressFamily = "dual",
                DestinationScope = "node"
            }
        };
        profiles.AddRange(Zapret2ProfileManager.Instance.GetAllProfiles());

        Profiles.ReplaceRange(profiles);
        SelectedProfile = profiles.FirstOrDefault(x => x.Id == selectId) ?? profiles.FirstOrDefault();
    }

    public Zapret2ProfileDefinition NewCustomProfile()
    {
        var profile = new Zapret2ProfileDefinition
        {
            Name = "Custom TLS profile",
            Payload = "tls_client_hello",
            L7 = "tls",
            Positions = "0,midsld",
            Repeats = 260,
            IpId = "rnd",
            PortMode = "node",
            FixedPort = 443,
            AddressFamily = "ipv4",
            DestinationScope = "node",
            InterfaceName = string.Empty
        };

        Profiles.Add(profile);
        SelectedProfile = profile;
        StatusText = "New profile. Edit the fields, then Save.";
        return profile;
    }

    public Zapret2ProfileDefinition SaveSelectedProfile()
    {
        if (SelectedProfile is null || SelectedProfile.IsBuiltIn || SelectedProfile.Id == BypassProfileManager.DirectProfileId)
        {
            throw new InvalidOperationException("Built-in profiles cannot be edited.");
        }

        var saved = Zapret2ProfileManager.Instance.SaveCustomProfile(SelectedProfile);
        RefreshProfiles(saved.Id);
        RefreshCandidates();
        StatusText = $"Saved: {saved.Name}";
        return saved;
    }

    public bool DeleteSelectedProfile()
    {
        if (SelectedProfile is null || SelectedProfile.IsBuiltIn)
        {
            return false;
        }

        var id = SelectedProfile.Id;
        var removed = Zapret2ProfileManager.Instance.DeleteCustomProfile(id);
        if (removed)
        {
            RefreshProfiles();
            RefreshCandidates();
            StatusText = "Custom profile deleted. Existing node preference is preserved until you choose another profile or Direct.";
        }

        return removed;
    }

    public string ExportSelectedProfile()
    {
        if (SelectedProfile is null)
        {
            throw new InvalidOperationException("Select a custom profile first.");
        }

        return Zapret2ProfileManager.Instance.ExportProfile(SelectedProfile.Id);
    }

    public Zapret2ProfileDefinition ImportProfile(string json)
    {
        var imported = Zapret2ProfileManager.Instance.ImportProfile(json);
        RefreshProfiles(imported.Id);
        RefreshCandidates();
        StatusText = $"Imported: {imported.Name}";
        return imported;
    }

    public void RefreshCandidates()
    {
        if (CurrentNode is null)
        {
            Candidates.Clear();
            return;
        }

        var previous = Candidates.ToDictionary(x => x.ProfileId, x => x.IsSelected, StringComparer.Ordinal);
        var items = new List<BypassTestCandidateItem>
        {
            new()
            {
                ProfileId = BypassProfileManager.DirectProfileId,
                Name = "Direct · always included",
                IsSelected = true,
                CanToggle = false
            }
        };

        foreach (var profile in Zapret2ProfileManager.Instance.GetAllProfiles()
                     .Where(profile => BypassProfileManager.IsCompatible(CurrentNode, profile)))
        {
            var defaultSelected = profile.Id == BypassProfileManager.ZapretTlsGenericProfileId
                || (profile.Id == BypassProfileManager.ZapretTlsWsProfileId
                    && string.Equals(CurrentNode.GetNetwork(), "ws", StringComparison.OrdinalIgnoreCase));

            items.Add(new BypassTestCandidateItem
            {
                ProfileId = profile.Id,
                Name = profile.Name,
                IsSelected = previous.TryGetValue(profile.Id, out var selected) ? selected : defaultSelected
            });
        }

        Candidates.ReplaceRange(items);
    }

    public async Task<BypassAutoTestRunResult> RunTestsAsync()
    {
        if (CurrentNode is null)
        {
            throw new InvalidOperationException("Select a node before testing bypass profiles.");
        }

        var selected = Candidates
            .Where(x => x.IsSelected && x.ProfileId != BypassProfileManager.DirectProfileId)
            .Select(x => x.ProfileId)
            .ToList();

        _testCts?.Dispose();
        _testCts = new CancellationTokenSource();
        IsTesting = true;
        StatusText = $"Testing {selected.Count + 1} candidates · isolated/concurrent where safe · no total budget";
        Results.Clear();

        try
        {
            var run = await BypassAutoTestManager.Instance.RunAsync(CurrentNode, selected, _testCts.Token);
            Results.ReplaceRange(run.Results);
            StatusText = run.Summary;
            return run;
        }
        catch (OperationCanceledException)
        {
            StatusText = "Test cancelled. Cleanup completed.";
            return new BypassAutoTestRunResult([], false, StatusText);
        }
        finally
        {
            IsTesting = false;
        }
    }

    public void CancelTests()
    {
        _testCts?.Cancel();
    }

    public void UseSelectedResult()
    {
        if (CurrentNode is null || SelectedResult is null)
        {
            throw new InvalidOperationException("Select a test result first.");
        }

        if (SelectedResult.Status != BypassTestStatus.Pass)
        {
            throw new InvalidOperationException("Only a PASS result can be saved as the preferred bypass.");
        }

        BypassProfileManager.Instance.SetPreferredProfileId(CurrentNode.IndexId, SelectedResult.ProfileId);
        RefreshPreferred();
        StatusText = $"Preferred bypass saved: {SelectedResult.ProfileName}. It applies on the next connection.";
    }

    public void UseDirect()
    {
        if (CurrentNode is null)
        {
            return;
        }

        BypassProfileManager.Instance.ClearPreferredProfileId(CurrentNode.IndexId);
        RefreshPreferred();
        StatusText = "Preferred bypass cleared. Direct will be used on the next connection.";
    }

    public void UseSelectedProfile()
    {
        if (CurrentNode is null || SelectedProfile is null)
        {
            throw new InvalidOperationException("Select a bypass profile first.");
        }

        if (!BypassProfileManager.IsCompatible(CurrentNode, SelectedProfile.Id))
        {
            throw new InvalidOperationException("This bypass profile is not compatible with the selected node.");
        }

        BypassProfileManager.Instance.SetPreferredProfileId(CurrentNode.IndexId, SelectedProfile.Id);
        RefreshPreferred();
        StatusText = $"Preferred bypass saved: {BypassProfileManager.GetDisplayName(SelectedProfile.Id)}. It applies on the next connection.";
    }

    private void RefreshPreferred()
    {
        if (CurrentNode is null)
        {
            PreferredLabel = "Preferred: Direct";
            return;
        }

        var id = BypassProfileManager.Instance.GetPreferredProfileId(CurrentNode.IndexId);
        PreferredLabel = $"Preferred: {BypassProfileManager.GetDisplayName(id)}";
    }
}
