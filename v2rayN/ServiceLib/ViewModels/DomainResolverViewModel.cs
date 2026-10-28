namespace ServiceLib.ViewModels;

public partial class DomainResolverViewModel : MyReactiveObject
{
    private CancellationTokenSource? _runCts;
    private readonly ProfileItem? _initialNode;

    public BulkObservableCollection<DomainResolverTarget> Targets { get; } = [];
    public BulkObservableCollection<ConnectionCapabilityItem> Capabilities { get; } = [];
    public BulkObservableCollection<DomainCandidateResult> Results { get; } = [];

    [Reactive]
    public partial DomainResolverTarget? SelectedTarget { get; set; }

    [Reactive]
    public partial DomainCandidateResult? SelectedResult { get; set; }

    [Reactive]
    public partial string ManualCandidate { get; set; } = string.Empty;

    [Reactive]
    public partial string CurrentNodeLabel { get; set; } = "No active node";

    [Reactive]
    public partial string StatusText { get; set; } = "Ready";

    [Reactive]
    public partial bool IsTesting { get; set; }

    public ProfileItem? CurrentNode { get; private set; }

    public DomainResolverViewModel(ProfileItem? initialNode = null)
    {
        _config = AppManager.Instance.Config;
        _initialNode = initialNode;
    }

    public async Task InitializeAsync()
    {
        CurrentNode = _initialNode ?? await ConfigHandler.GetDefaultServer(_config);
        CurrentNodeLabel = CurrentNode is null
            ? "No active node"
            : $"{CurrentNode.GetDisplayName()} · {CurrentNode.ConfigType} · {CurrentNode.GetNetwork()} · {CurrentNode.Port}";

        RefreshTargets();
        RefreshCapabilities();

        StatusText = CurrentNode is null
            ? "Select a node before finding a working domain."
            : Targets.Count == 0
                ? "The selected node has no supported hostname field for Domain Resolver."
                : "Ready · every discovered candidate will be full-tunnel tested concurrently; only each candidate's dead-connection timeout is bounded.";
    }

    public async Task<DomainResolverRunResult> RunAsync()
    {
        if (CurrentNode is null)
        {
            throw new InvalidOperationException("Select a node before finding a working domain.");
        }

        if (SelectedTarget is null)
        {
            throw new InvalidOperationException("This node has no supported hostname field.");
        }

        _runCts?.Dispose();
        _runCts = new CancellationTokenSource();
        IsTesting = true;
        Results.Clear();
        StatusText = $"Testing every discovered {SelectedTarget.DisplayName} candidate concurrently. The node is not changed until Use is selected.";

        try
        {
            var run = await DomainCandidateResolverManager.Instance.RunAsync(
                CurrentNode,
                SelectedTarget,
                ManualCandidate,
                _runCts.Token);
            Results.ReplaceRange(run.Results);
            StatusText = run.Summary;
            return run;
        }
        finally
        {
            IsTesting = false;
        }
    }

    public void Cancel()
    {
        _runCts?.Cancel();
    }

    public async Task ApplySelectedAsync()
    {
        if (CurrentNode is null || SelectedTarget is null || SelectedResult is null)
        {
            throw new InvalidOperationException("Select a verified PASS result first.");
        }

        if (SelectedResult.Status != DomainCandidateStatus.Pass || !SelectedResult.FullVerified)
        {
            throw new InvalidOperationException("Only a fully verified PASS result can be applied.");
        }

        var field = SelectedTarget.Field;
        CurrentNode = await DomainCandidateResolverManager.Instance.ApplyCandidateAsync(
            CurrentNode,
            SelectedTarget,
            SelectedResult);

        RefreshTargets(field);
        RefreshCapabilities();
        StatusText = $"Applied {SelectedResult.Candidate} to {SelectedTarget?.DisplayName}.";
    }

    private void RefreshTargets(DomainCandidateField? selectField = null)
    {
        var targets = CurrentNode is null
            ? []
            : DomainCandidateResolverManager.Instance.GetTargets(CurrentNode).ToList();

        Targets.ReplaceRange(targets);
        SelectedTarget = selectField.HasValue
            ? targets.FirstOrDefault(x => x.Field == selectField.Value) ?? targets.FirstOrDefault()
            : targets.FirstOrDefault();
    }

    private void RefreshCapabilities()
    {
        Capabilities.ReplaceRange(DomainCandidateResolverManager.Instance.GetCapabilitySummary(CurrentNode));
    }
}
