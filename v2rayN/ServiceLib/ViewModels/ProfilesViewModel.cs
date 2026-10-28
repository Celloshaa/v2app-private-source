namespace ServiceLib.ViewModels;

public partial class ProfilesViewModel : MyReactiveObject
{
    public Interaction<string, bool> ShowYesNoInteraction { get; } = new();
    public Interaction<ProfileItem, bool> SaveFileDialogInteraction { get; } = new();
    public Interaction<string, RxVoid> SetClipboardDataInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> ProfilesFocusInteraction { get; } = new();
    public Interaction<string, RxVoid> ShareServerInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> DispatcherRefreshServersBizInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> AdjustMainLvColWidthInteraction { get; } = new();

    public EventChannel<RxVoid> ReloadRequested { get; } = new();
    public EventChannel<RxVoid> RefreshServersRequested { get; } = new();

    #region private prop

    private string _serverFilter = string.Empty;
    private readonly Dictionary<string, bool> _dicHeaderSort = new();
    private SpeedtestService? _speedtestService;
    private CancellationTokenSource? _smartTestCts;
    private string? _pendingSelectIndexId;

    #endregion private prop

    #region ObservableCollection

    public BulkObservableCollection<ProfileItemModel> ProfileItems { get; } = [];

    public BulkObservableCollection<SubItem> SubItems { get; } = [];

    [Reactive]
    public partial ProfileItemModel SelectedProfile { get; set; }

    public IList<ProfileItemModel> SelectedProfiles { get; set; }

    [Reactive]
    public partial SubItem SelectedSub { get; set; }

    [Reactive]
    public partial SubItem SelectedMoveToGroup { get; set; }

    [Reactive]
    public partial string ServerFilter { get; set; }

    [Reactive]
    public partial string SmartTestStatus { get; set; } = "Smart Test ready";

    [Reactive]
    public partial string ActiveRouteLabel { get; set; } = "Active route: none";

    [Reactive]
    public partial bool IsSmartTesting { get; set; }

    #endregion ObservableCollection

    #region Menu

    //servers delete
    public ReactiveCommand<RxVoid, RxVoid> EditServerCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> RemoveServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RemoveDuplicateServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> CopyServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SetDefaultServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> ShareServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> GenGroupAllServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> GenGroupRegionServerCmd { get; }

    //servers move
    public ReactiveCommand<RxVoid, RxVoid> MoveTopCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> MoveUpCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> MoveDownCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> MoveBottomCmd { get; }
    public ReactiveCommand<SubItem, RxVoid> MoveToGroupCmd { get; }

    //servers ping
    public ReactiveCommand<RxVoid, RxVoid> MixedTestServerCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> TcpingServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RealPingServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> UdpTestServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SpeedServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SortServerResultCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RemoveInvalidServerResultCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> FastRealPingCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> CloudflareTunnelTestCmd { get; }

    //servers export
    public ReactiveCommand<RxVoid, RxVoid> Export2ClientConfigCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> Export2ClientConfigClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2ShareUrlCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2ShareUrlBase64Cmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2InnerUriCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> AddSubCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> EditSubCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> DeleteSubCmd { get; }

    #endregion Menu

    #region Init

    public ProfilesViewModel()
    {
        _config = AppManager.Instance.Config;

        #region WhenAnyValue && ReactiveCommand

        var canEditRemove = this.WhenAnyValue(
           x => x.SelectedProfile,
           CanOperateProfile);
        var canActivate = this.WhenAnyValue(
            x => x.SelectedProfile,
            CanActivateProfile);

        this.WhenAnyValue(x => x.SelectedSub)
            .Where(y => y != null && !y.Remarks.IsNullOrEmpty() && _config.SubIndexId != y.Id)
            .SubscribeAsync(async _ => await SubSelectedChangedAsync());
        this.WhenAnyValue(x => x.SelectedMoveToGroup)
            .Where(y => y != null && !y.Remarks.IsNullOrEmpty())
            .SubscribeAsync(async _ => await MoveToGroup());

        this.WhenAnyValue(x => x.ServerFilter)
            .Where(y => y != null && _serverFilter != y)
            .SubscribeAsync(async _ => await ServerFilterChanged());

        //servers delete
        EditServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditServerAsync();
        }, canEditRemove);
        RemoveServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveServerAsync();
        }, canEditRemove);
        RemoveDuplicateServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveDuplicateServer();
        });
        CopyServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await CopyServer();
        }, canEditRemove);
        SetDefaultServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ActivateSelectedAsync();
        }, canActivate);
        ShareServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ShareServerAsync();
        }, canEditRemove);
        GenGroupAllServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await GenGroupAllServer();
        }, canEditRemove);
        GenGroupRegionServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await GenGroupRegionServer();
        }, canEditRemove);

        //servers move
        MoveTopCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Top);
        }, canEditRemove);
        MoveUpCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Up);
        }, canEditRemove);
        MoveDownCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Down);
        }, canEditRemove);
        MoveBottomCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Bottom);
        }, canEditRemove);
        MoveToGroupCmd = ReactiveCommand.CreateFromTask<SubItem>(async sub =>
        {
            SelectedMoveToGroup = sub;
        });

        //servers ping
        FastRealPingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RunSmartTestAsync(ConnectionLabProbeTarget.Normal);
        });
        CloudflareTunnelTestCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RunSmartTestAsync(ConnectionLabProbeTarget.CloudflareTunnel);
        });
        MixedTestServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Mixedtest);
        });
        TcpingServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Tcping);
        }, canEditRemove);
        RealPingServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Realping);
        }, canEditRemove);
        UdpTestServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.UdpTest);
        }, canEditRemove);
        SpeedServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Speedtest);
        }, canEditRemove);
        SortServerResultCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SortServer(nameof(EServerColName.DelayVal));
        });
        RemoveInvalidServerResultCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveInvalidServerResult();
        });
        //servers export
        Export2ClientConfigCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ClientConfigAsync(false);
        }, canEditRemove);
        Export2ClientConfigClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ClientConfigAsync(true);
        }, canEditRemove);
        Export2ShareUrlCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ShareUrlAsync(false);
        }, canEditRemove);
        Export2ShareUrlBase64Cmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ShareUrlAsync(true);
        }, canEditRemove);
        Export2InnerUriCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2InnerUrlAsync();
        }, canEditRemove);

        //Subscription
        AddSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditSubAsync(true);
        });
        EditSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditSubAsync(false);
        });
        DeleteSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await DeleteSubAsync();
        });

        #endregion WhenAnyValue && ReactiveCommand

        #region AppEvents

        AppEvents.CoreStateChanged
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async _ =>
            {
                RefreshRuntimeConnectionStates();
                await RefreshActiveRouteLabelAsync();
            });

        AppEvents.DispatcherStatisticsRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async result => await UpdateStatistics(result));

        #endregion AppEvents

        _ = Init();
    }

    private async Task Init()
    {
        SelectedProfile = new();
        SelectedSub = new();
        SelectedMoveToGroup = new();

        await RefreshSubscriptions();
        //await RefreshServers();
    }

    #endregion Init

    #region Actions

    private void Reload()
    {
        ReloadRequested.Publish();
    }

    public async Task SetSpeedTestResult(SpeedTestResult result)
    {
        if (result.IndexId.IsNullOrEmpty())
        {
            NoticeManager.Instance.SendMessageEx(result.Delay);
            NoticeManager.Instance.Enqueue(result.Delay);
            return;
        }
        var item = ProfileItems.FirstOrDefault(it => it.IndexId == result.IndexId);
        if (item == null)
        {
            return;
        }

        if (result.Delay.IsNotEmpty())
        {
            item.Delay = result.Delay.ToInt();
            item.DelayVal = result.Delay ?? string.Empty;
        }
        if (result.Speed.IsNotEmpty())
        {
            item.SpeedVal = result.Speed ?? string.Empty;
        }
        if (result.IpInfo.IsNotEmpty())
        {
            item.IpInfo = result.IpInfo ?? string.Empty;
        }
        await Task.CompletedTask;
    }

    public async Task UpdateStatistics(ServerSpeedItem update)
    {
        try
        {
            var activeChild = ProfileItems.FirstOrDefault(row => row.IsConnectionCondition
                && row.ParentIndexId == update.IndexId && row.IsActive);
            var liveRunning = activeChild is not null
                && (CoreManager.Instance.IsRouteRunning(activeChild.ParentIndexId, activeChild.ConnectionStrategyId)
                    || update.ProxyUp > 0
                    || update.ProxyDown > 0);
            ApplyStatisticsToLogicalOwner(ProfileItems, update, liveRunning);
        }
        catch
        {
        }
        await Task.CompletedTask;
    }

    #endregion Actions

    #region Servers && Groups

    private async Task SubSelectedChangedAsync()
    {
        _config.SubIndexId = SelectedSub?.Id;

        await RefreshServers();

        await ProfilesFocusInteraction.HandleSafe(RxVoid.Default);
    }

    private async Task ServerFilterChanged()
    {
        _serverFilter = ServerFilter;
        if (_serverFilter.IsNullOrEmpty())
        {
            await RefreshServers();
        }
    }

    public async Task RefreshServers()
    {
        RefreshServersRequested.Publish();

        // await Task.Delay(200);

        await Task.CompletedTask;
    }

    public async Task RefreshServersBiz()
    {
        var previousSelectionId = SelectedProfile?.IndexId;
        var lstModel = await GetProfileItemsEx(_config.SubIndexId, _serverFilter);

        ProfileItems.ReplaceRange(lstModel ?? []);
        if (lstModel?.Count > 0)
        {
            ProfileItemModel? selected = null;
            if (!_pendingSelectIndexId.IsNullOrEmpty())
            {
                selected = lstModel.FirstOrDefault(t => t.IndexId == _pendingSelectIndexId);
                _pendingSelectIndexId = null;
            }
            selected ??= previousSelectionId.IsNullOrEmpty()
                ? null
                : lstModel.FirstOrDefault(t => t.IndexId == previousSelectionId);
            selected ??= lstModel.FirstOrDefault(t => t.IsActive);
            selected ??= lstModel.FirstOrDefault(t => t.IndexId == _config.IndexId);
            SelectedProfile = selected ?? lstModel.First();
        }

        await RefreshActiveRouteLabelAsync();
        await DispatcherRefreshServersBizInteraction.HandleSafe(RxVoid.Default);
    }

    public async Task RefreshSubscriptions()
    {
        var subItems = await AppManager.Instance.SubItems();
        subItems.Insert(0, new SubItem { Remarks = ResUI.AllGroupServers });

        SubItems.ReplaceRange(subItems);

        SelectedSub = (_config.SubIndexId.IsNotEmpty()
                        ? subItems.FirstOrDefault(t => t.Id == _config.SubIndexId)
                        : null) ?? subItems.FirstOrDefault();
    }

    public async Task AdjustMainLvColWidth()
    {
        await AdjustMainLvColWidthInteraction.HandleSafe(RxVoid.Default);
    }

    private async Task<List<ProfileItemModel>?> GetProfileItemsEx(string subid, string filter)
    {
        var lstModel = await AppManager.Instance.ProfileModels(_config.SubIndexId, filter);

        await ConfigHandler.SetDefaultServer(_config, lstModel);

        var lstServerStat = StatisticsManager.Instance.ServerStat ?? [];
        var lstProfileExs = await ProfileExManager.Instance.GetProfileExs();
        lstModel = (from t in lstModel
                    join t2 in lstServerStat on t.IndexId equals t2.IndexId into t2b
                    from t22 in t2b.DefaultIfEmpty()
                    join t3 in lstProfileExs on t.IndexId equals t3.IndexId into t3b
                    from t33 in t3b.DefaultIfEmpty()
                    select new ProfileItemModel
                    {
                        IndexId = t.IndexId,
                        ConfigType = t.ConfigType,
                        Remarks = t.ConfigType == EConfigType.SlipNet
                            ? SlipNetFmt.GetDisplayName(t.Address, t.Remarks)
                            : t.Remarks,
                        Address = t.ConfigType == EConfigType.SlipNet ? SlipNetFmt.MaskUri(t.Address) : t.Address,
                        Port = t.ConfigType == EConfigType.SlipNet ? 0 : t.Port,
                        //Security = t.Security,
                        Network = t.Network,
                        StreamSecurity = t.StreamSecurity,
                        Subid = t.Subid,
                        SubRemarks = t.SubRemarks,
                        IsActive = t.IndexId == _config.IndexId,
                        Sort = t33?.Sort ?? 0,
                        Delay = t33?.Delay ?? 0,
                        Speed = t33?.Speed ?? 0,
                        DelayVal = t33?.Delay != 0 ? $"{t33?.Delay}" : string.Empty,
                        SpeedVal = t33?.Speed > 0 ? $"{t33?.Speed}" : t33?.Message ?? string.Empty,
                        IpInfo = t33?.IpInfo ?? string.Empty,
                        TodayDown = t22 == null ? "" : Utils.HumanFy(t22.TodayDown),
                        TodayUp = t22 == null ? "" : Utils.HumanFy(t22.TodayUp),
                        TotalDown = t22 == null ? "" : Utils.HumanFy(t22.TotalDown),
                        TotalUp = t22 == null ? "" : Utils.HumanFy(t22.TotalUp)
                    }).OrderBy(t => t.Sort).ToList();

        return await AddConnectionConditionRowsAsync(lstModel);
    }

    private async Task<List<ProfileItemModel>> AddConnectionConditionRowsAsync(List<ProfileItemModel> parentRows)
    {
        if (parentRows.Count == 0)
        {
            return parentRows;
        }

        var canonical = await AppManager.Instance.GetProfileItemsOrderedByIndexIds(parentRows.Select(x => x.IndexId));
        var byId = canonical
            .Where(x => !x.IndexId.IsNullOrEmpty())
            .ToDictionary(x => x.IndexId, StringComparer.Ordinal);
        var results = ConnectionLabManager.Instance.ResultSnapshot();
        var rows = new List<ProfileItemModel>(parentRows.Count * 4);

        foreach (var parent in parentRows)
        {
            if (!byId.TryGetValue(parent.IndexId, out var node))
            {
                rows.Add(parent);
                continue;
            }

            var matrixNode = ConnectionLabManager.BuildMatrix([node], results).Single();
            parent.CanResolveDomains = matrixNode.CanResolveDomains;
            var activeStrategyId = parent.IndexId == _config.IndexId
                ? ConnectionLabManager.GetActiveStrategyId(node, _config)
                : string.Empty;
            var hasActiveChild = matrixNode.Strategies.Any(strategy => strategy.StrategyId == activeStrategyId);
            if (hasActiveChild)
            {
                parent.IsActive = false;
            }
            rows.Add(parent);

            ProfileItemModel? activeChild = null;
            foreach (var strategy in matrixNode.Strategies)
            {
                var isActive = strategy.StrategyId == activeStrategyId;
                var child = CreateConditionRow(
                    parent,
                    strategy,
                    isActive,
                    CoreManager.Instance.IsRouteRunning(parent.IndexId, strategy.StrategyId));
                rows.Add(child);
                if (isActive)
                {
                    activeChild = child;
                }
            }

            if (activeChild is not null)
            {
                MoveTrafficDisplay(parent, activeChild);
            }
        }

        return rows;
    }

    internal static ProfileItemModel CreateConditionRow(
        ProfileItemModel parent,
        ConnectionLabStrategyItem strategy,
        bool isActive = false,
        bool isLiveRunning = false)
    {
        var testState = strategy.Status?.ToString().ToUpperInvariant() ?? "NOT TESTED";
        var testStage = DescribeConnectionStage(strategy.ResultStage);
        var testReason = DescribeConnectionReason(strategy.Status, strategy.Reason);
        var state = isActive ? (isLiveRunning ? "CONNECTED" : "SELECTED") : testState;
        var stage = isActive ? (isLiveRunning ? "Active route" : "Selected route") : testStage;
        var reason = isActive
            ? (isLiveRunning ? "Selected route is running." : "Selected route is not currently running.")
            : testReason;
        return new ProfileItemModel
        {
            IndexId = $"condition:{parent.IndexId}:{strategy.StrategyId}",
            ConfigType = parent.ConfigType,
            IsActive = isActive,
            IsConnectionCondition = true,
            ParentIndexId = parent.IndexId,
            ConnectionStrategyId = strategy.StrategyId,
            ConnectionStrategyName = strategy.StrategyName,
            ConnectionState = state,
            ConnectionStage = stage,
            ConnectionReason = reason,
            ConnectionEvidence = strategy.Evidence,
            LastTestState = testState,
            LastTestStage = testStage,
            LastTestReason = testReason,
            Remarks = $"    ↳ {strategy.StrategyName}",
            Address = string.Empty,
            Port = 0,
            Network = string.Empty,
            StreamSecurity = string.Empty,
            Subid = parent.Subid,
            SubRemarks = string.Empty,
            Sort = parent.Sort,
            Delay = strategy.ElapsedMs is null ? 0 : (int)Math.Min(int.MaxValue, strategy.ElapsedMs.Value),
            DelayVal = FormatConditionLatency(strategy.ElapsedMs, strategy.ProbeTarget),
            SpeedVal = strategy.IsBest ? "BEST" : string.Empty,
            IpInfo = strategy.Evidence
        };
    }


    private void RefreshRuntimeConnectionStates()
    {
        foreach (var row in ProfileItems.Where(row => row.IsConnectionCondition))
        {
            ApplyRuntimeStateToRow(row,
                CoreManager.Instance.IsRouteRunning(row.ParentIndexId, row.ConnectionStrategyId));
        }
    }

    internal static void ApplyRuntimeStateToRow(ProfileItemModel row, bool liveRunning)
    {
        if (!row.IsConnectionCondition)
        {
            return;
        }

        row.ConnectionState = row.IsActive
            ? (liveRunning ? "CONNECTED" : "SELECTED")
            : row.LastTestState;
        row.ConnectionStage = row.IsActive
            ? (liveRunning ? "Active route" : "Selected route")
            : row.LastTestStage;
        row.ConnectionReason = row.IsActive
            ? (liveRunning ? "Selected route is running." : "Selected route is not currently running.")
            : row.LastTestReason;
    }

    internal static ProfileItemModel? ApplyStatisticsToLogicalOwner(
        IEnumerable<ProfileItemModel> rows,
        ServerSpeedItem update,
        bool liveRunning)
    {
        var parent = rows.FirstOrDefault(row => !row.IsConnectionCondition && row.IndexId == update.IndexId);
        var activeChild = rows.FirstOrDefault(row => row.IsConnectionCondition
            && row.ParentIndexId == update.IndexId
            && row.IsActive);
        var owner = activeChild ?? parent;
        if (owner is null)
        {
            return null;
        }

        if (activeChild is not null && parent is not null)
        {
            ClearTrafficDisplay(parent);
        }

        owner.TodayDown = Utils.HumanFy(update.TodayDown);
        owner.TodayUp = Utils.HumanFy(update.TodayUp);
        owner.TotalDown = Utils.HumanFy(update.TotalDown);
        owner.TotalUp = Utils.HumanFy(update.TotalUp);

        if (activeChild is not null)
        {
            var effectiveLiveRunning = liveRunning || update.ProxyUp > 0 || update.ProxyDown > 0;
            ApplyRuntimeStateToRow(activeChild, effectiveLiveRunning);
            if (effectiveLiveRunning && (update.ProxyUp > 0 || update.ProxyDown > 0))
            {
                owner.ConnectionStage = "Live traffic";
                owner.ConnectionReason = "Active route is carrying proxy traffic.";
            }
        }

        return owner;
    }

    internal static void MoveTrafficDisplay(ProfileItemModel source, ProfileItemModel destination)
    {
        destination.TodayDown = source.TodayDown;
        destination.TodayUp = source.TodayUp;
        destination.TotalDown = source.TotalDown;
        destination.TotalUp = source.TotalUp;
        ClearTrafficDisplay(source);
    }

    private static void ClearTrafficDisplay(ProfileItemModel row)
    {
        row.TodayDown = string.Empty;
        row.TodayUp = string.Empty;
        row.TotalDown = string.Empty;
        row.TotalUp = string.Empty;
    }

    internal static string FormatConditionLatency(
        long? elapsedMs,
        ConnectionLabProbeTarget? probeTarget)
    {
        if (elapsedMs is null)
        {
            return "—";
        }

        return probeTarget switch
        {
            ConnectionLabProbeTarget.CloudflareTunnel => $"CF {elapsedMs} ms",
            ConnectionLabProbeTarget.Normal => $"Normal {elapsedMs} ms",
            _ => $"{elapsedMs} ms"
        };
    }

    internal static string DescribeConnectionStage(ConnectionLabResultStage stage)
        => stage switch
        {
            ConnectionLabResultStage.NotTested => "Not tested",
            ConnectionLabResultStage.IsolationGuard => "Isolation guard",
            ConnectionLabResultStage.Preparation => "Preparing test runtime",
            ConnectionLabResultStage.Configuration => "Configuration",
            ConnectionLabResultStage.CoreStartup => "Core startup",
            ConnectionLabResultStage.SocksReadiness => "SOCKS readiness",
            ConnectionLabResultStage.NormalEgress => "Normal egress verified",
            ConnectionLabResultStage.CloudflareHttp2Tls => "Cloudflare HTTP/2 TLS verified",
            ConnectionLabResultStage.Runtime => "Test runtime",
            _ => "Test runtime"
        };

    internal static string DescribeConnectionReason(BypassTestStatus? status, string? reason)
    {
        if (status is null)
        {
            return "Run Normal or Cloudflare Test";
        }

        var text = reason?.Trim() ?? string.Empty;
        if (!text.IsNullOrEmpty())
        {
            return text.Length <= 120 ? text : $"{text[..117]}…";
        }

        return status switch
        {
            BypassTestStatus.Pass => "Connection verified now",
            BypassTestStatus.Timeout => "No response within the 5 s route budget",
            BypassTestStatus.Error => "Local test harness error",
            _ => "Egress verification failed"
        };
    }

    #endregion Servers && Groups

    #region Add Servers

    private async Task<List<ProfileItem>?> GetProfileItems(bool latest)
    {
        var lstSelected = new List<ProfileItem>();
        if (SelectedProfiles == null || SelectedProfiles.Count <= 0)
        {
            return null;
        }

        var orderProfiles = SelectedProfiles
            .Where(CanOperateProfile)
            .OrderBy(t => t.Sort)
            .ToList();
        var effectiveIds = orderProfiles
            .Select(GetProfileIndexId)
            .Where(id => !id.IsNullOrEmpty())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (effectiveIds.Count == 0)
        {
            return null;
        }

        if (latest || orderProfiles.Any(t => t.IsConnectionCondition || t.ConfigType == EConfigType.SlipNet))
        {
            lstSelected.AddRange(await AppManager.Instance.GetProfileItemsOrderedByIndexIds(effectiveIds));
        }
        else
        {
            lstSelected = JsonUtils.Deserialize<List<ProfileItem>>(JsonUtils.Serialize(orderProfiles));
        }

        return lstSelected;
    }

    public async Task EditServerAsync()
    {
        var profileIndexId = GetProfileIndexId(SelectedProfile);
        if (profileIndexId.IsNullOrEmpty())
        {
            return;
        }
        var item = await AppManager.Instance.GetProfileItem(profileIndexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }
        var eConfigType = item.ConfigType;

        bool? ret = false;
        if (eConfigType == EConfigType.SlipNet)
        {
            var slipNetViewModel = new SlipNetViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(slipNetViewModel);
        }
        else if (eConfigType is EConfigType.Custom or EConfigType.Outbound)
        {
            var addServer2ViewModel = new AddServer2ViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addServer2ViewModel);
        }
        else if (eConfigType.IsGroupType())
        {
            var addGroupServerViewModel = new AddGroupServerViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addGroupServerViewModel);
        }
        else
        {
            var addServerViewModel = new AddServerViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addServerViewModel);
        }
        if (ret == true)
        {
            await RefreshServers();
            if (item.IndexId == _config.IndexId)
            {
                Reload();
            }
        }
    }

    public async Task RemoveServerAsync()
    {
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }
        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }
        var exists = lstSelected.Exists(t => t.IndexId == _config.IndexId);

        await ConfigHandler.RemoveServers(_config, lstSelected);
        NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
        if (lstSelected.Count == ProfileItems.Count(x => !x.IsConnectionCondition))
        {
            ProfileItems.Clear();
        }
        await RefreshServers();
        if (exists)
        {
            Reload();
        }
    }

    private async Task RemoveDuplicateServer()
    {
        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }

        var tuple = await ConfigHandler.DedupServerList(_config, _config.SubIndexId);
        if (tuple.Item1 > 0 || tuple.Item2 > 0)
        {
            await RefreshServers();
            Reload();
        }
        NoticeManager.Instance.Enqueue(string.Format(ResUI.RemoveDuplicateServerResult, tuple.Item1, tuple.Item2));
    }

    private async Task CopyServer()
    {
        // Fetch canonical records so masked SlipNet display values are never persisted as copies.
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }
        if (await ConfigHandler.CopyServer(_config, lstSelected) == 0)
        {
            await RefreshServers();
            NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
        }
    }

    public async Task SetDefaultServer()
    {
        if (SelectedProfile?.IsConnectionCondition == true || string.IsNullOrEmpty(SelectedProfile?.IndexId))
        {
            return;
        }
        await SetDefaultServer(SelectedProfile.IndexId);
    }

    public async Task SetDefaultServer(string? indexId)
    {
        if (indexId.IsNullOrEmpty())
        {
            return;
        }
        if (indexId == _config.IndexId)
        {
            return;
        }
        var item = await AppManager.Instance.GetProfileItem(indexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }

        if (await ConfigHandler.SetDefaultServerIndex(_config, indexId) == 0)
        {
            await RefreshServers();
            Reload();
        }
    }

    public async Task ShareServerAsync()
    {
        var item = await AppManager.Instance.GetProfileItem(GetProfileIndexId(SelectedProfile));
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }
        var url = FmtHandler.GetShareUri(item);
        if (url.IsNullOrEmpty())
        {
            return;
        }

        await ShareServerInteraction.HandleSafe(url);
    }

    private async Task GenGroupAllServer()
    {
        var ret = await ConfigHandler.AddGroupAllServer(_config, SelectedSub);
        if (ret.Success != true)
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
            return;
        }
        _pendingSelectIndexId = ret.Data?.ToString();
        await RefreshServers();
    }

    private async Task GenGroupRegionServer()
    {
        var ret = await ConfigHandler.AddGroupRegionServer(_config, SelectedSub);
        if (ret.Success != true)
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
            return;
        }
        var indexIdList = ret.Data as List<string>;
        _pendingSelectIndexId = indexIdList?.FirstOrDefault();
        await RefreshServers();
    }

    public async Task SortServer(string colName)
    {
        if (colName.IsNullOrEmpty())
        {
            return;
        }

        _dicHeaderSort.TryAdd(colName, true);
        _dicHeaderSort.TryGetValue(colName, out var asc);
        if (await ConfigHandler.SortServers(_config, _config.SubIndexId, colName, asc) != 0)
        {
            return;
        }
        _dicHeaderSort[colName] = !asc;
        await RefreshServers();
    }

    public async Task RemoveInvalidServerResult()
    {
        var count = await ConfigHandler.RemoveInvalidServerResult(_config, _config.SubIndexId);
        await RefreshServers();
        NoticeManager.Instance.Enqueue(string.Format(ResUI.RemoveInvalidServerResultTip, count));
    }

    //move server
    private async Task MoveToGroup()
    {
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }

        await ConfigHandler.MoveToGroup(_config, lstSelected, SelectedMoveToGroup.Id);
        NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);

        await RefreshServers();
        SelectedMoveToGroup = null;
        SelectedMoveToGroup = new();
    }

    public async Task MoveServer(EMove eMove)
    {
        var realRows = ProfileItems.Where(t => !t.IsConnectionCondition).ToList();
        var lstProfile = realRows.Select(t => t.IndexId).ToList();
        var index = lstProfile.IndexOf(GetProfileIndexId(SelectedProfile));
        if (index < 0)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }

        if (await ConfigHandler.MoveServer(_config, lstProfile, index, eMove) == 0)
        {
            await RefreshServers();
        }
    }

    public async Task MoveServerTo(int startIndex, ProfileItemModel targetItem)
    {
        if (targetItem.IsConnectionCondition)
        {
            return;
        }

        var realRows = ProfileItems.Where(t => !t.IsConnectionCondition).ToList();
        var targetIndex = realRows.IndexOf(targetItem);
        if (startIndex >= 0 && targetIndex >= 0 && startIndex != targetIndex)
        {
            var lstProfile = realRows.Select(t => t.IndexId).ToList();
            if (await ConfigHandler.MoveServer(_config, lstProfile, startIndex, EMove.Position, targetIndex) == 0)
            {
                await RefreshServers();
            }
        }
    }

    public static string GetProfileIndexId(ProfileItemModel? profile)
    {
        if (profile is null)
        {
            return string.Empty;
        }
        return profile.IsConnectionCondition ? profile.ParentIndexId : profile.IndexId;
    }

    internal static bool CanOperateProfile(ProfileItemModel? profile)
        => !GetProfileIndexId(profile).IsNullOrEmpty();

    internal static bool CanActivateProfile(ProfileItemModel? profile)
    {
        if (profile is null)
        {
            return false;
        }

        return profile.IsConnectionCondition
            ? !profile.ParentIndexId.IsNullOrEmpty() && !profile.ConnectionStrategyId.IsNullOrEmpty()
            : !profile.IndexId.IsNullOrEmpty();
    }

    public async Task ActivateSelectedAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        if (!SelectedProfile.IsConnectionCondition)
        {
            await SetDefaultServer();
            return;
        }

        _pendingSelectIndexId = SelectedProfile.IndexId;
        var result = await ConnectionLabManager.Instance.ConnectPairAsync(
            SelectedProfile.ParentIndexId,
            SelectedProfile.ConnectionStrategyId);
        SmartTestStatus = result.Message;
        NoticeManager.Instance.Enqueue(result.Message);
        await RefreshServersBiz();
        await RefreshActiveRouteLabelAsync();
    }

    public async Task RunSmartTestAsync(ConnectionLabProbeTarget probeTarget = ConnectionLabProbeTarget.Normal)
    {
        if (IsSmartTesting)
        {
            return;
        }

        var visibleParentIds = ProfileItems
            .Where(x => !x.IsConnectionCondition)
            .Select(x => x.IndexId)
            .Where(x => !x.IsNullOrEmpty())
            .ToList();
        var nodes = await AppManager.Instance.GetProfileItemsOrderedByIndexIds(visibleParentIds);
        if (nodes.Count == 0)
        {
            SmartTestStatus = "No configurations to test.";
            return;
        }

        _smartTestCts?.Dispose();
        _smartTestCts = new CancellationTokenSource();
        IsSmartTesting = true;
        var targetLabel = probeTarget == ConnectionLabProbeTarget.CloudflareTunnel ? "Cloudflare Tunnel Test" : "Normal Test";
        SmartTestStatus = $"{targetLabel} · starting all tests…";

        var progress = new Progress<ConnectionLabProgressUpdate>(ApplySmartTestProgress);
        try
        {
            var run = await ConnectionLabManager.Instance.RunAllAsync(nodes, _smartTestCts.Token, progress, probeTarget);
            SmartTestStatus = run.Summary;
        }
        catch (OperationCanceledException)
        {
            SmartTestStatus = "Smart Test cancelled · cleanup completed.";
        }
        finally
        {
            IsSmartTesting = false;
            await RefreshServersBiz();
            await RefreshActiveRouteLabelAsync();
        }
    }

    private void ApplySmartTestProgress(ConnectionLabProgressUpdate update)
    {
        var row = ProfileItems.FirstOrDefault(x => x.IsConnectionCondition
            && x.ParentIndexId == update.NodeId
            && x.ConnectionStrategyId == update.StrategyId);
        if (row is null)
        {
            return;
        }

        var status = ApplySmartTestProgressToRow(
            row,
            update,
            CoreManager.Instance.IsRouteRunning(row.ParentIndexId, row.ConnectionStrategyId));
        if (!status.IsNullOrEmpty())
        {
            SmartTestStatus = status;
        }
    }

    internal static string? ApplySmartTestProgressToRow(
        ProfileItemModel row,
        ConnectionLabProgressUpdate update,
        bool preserveLiveState = false)
    {
        switch (update.State)
        {
            case ConnectionLabProgressState.Testing:
                row.LastTestState = "TESTING";
                row.LastTestStage = update.Stage ?? "Preparing test";
                row.LastTestReason = update.Detail ?? "Test is running";
                ApplyRuntimeStateToRow(row, preserveLiveState);
                row.Delay = 0;
                row.DelayVal = "—";
                return $"Smart Test · {update.CompletedCount}/{update.TotalCount} · {row.LastTestStage}";
            case ConnectionLabProgressState.Completed when update.Result is { } result:
                var testState = result.Status.ToString().ToUpperInvariant();
                var testStage = DescribeConnectionStage(result.ResultStage);
                var testReason = DescribeConnectionReason(result.Status, result.Reason);
                row.LastTestState = testState;
                row.LastTestStage = testStage;
                row.LastTestReason = testReason;
                ApplyRuntimeStateToRow(row, preserveLiveState);
                row.Delay = (int)Math.Min(int.MaxValue, result.ElapsedMs);
                row.DelayVal = FormatConditionLatency(result.ElapsedMs, result.ProbeTarget);
                row.ConnectionEvidence = result.Evidence;
                row.IpInfo = result.Evidence;
                return $"Smart Test · {update.CompletedCount}/{update.TotalCount} · {testState} · {testStage}";
            default:
                return null;
        }
    }

    public void CancelSmartTest()
    {
        _smartTestCts?.Cancel();
    }

    private async Task RefreshActiveRouteLabelAsync()
    {
        var current = await ConfigHandler.GetDefaultServer(_config);
        if (current is null)
        {
            ActiveRouteLabel = "Active route: none";
            return;
        }

        var activeStrategyId = ConnectionLabManager.GetActiveStrategyId(current, _config);
        var condition = ConnectionLabManager.BuildPhase1Strategies(current)
            .FirstOrDefault(x => x.StrategyId == activeStrategyId)?.StrategyName
            ?? BypassProfileManager.GetDisplayName(activeStrategyId);

        var currentDisplayName = current.ConfigType == EConfigType.SlipNet
            ? SlipNetFmt.GetDisplayName(current.Address, current.Remarks)
            : current.Remarks;
        ActiveRouteLabel = $"{(CoreManager.Instance.IsRouteRunning(current.IndexId, activeStrategyId) ? "Active" : "Selected")}: {currentDisplayName} → {condition}";
    }

    public async Task ServerSpeedtest(ESpeedActionType actionType)
    {
        if (actionType == ESpeedActionType.Realping
            && await RunSelectedConnectionConditionTestAsync())
        {
            return;
        }

        List<ProfileItem>? lstSelected;
        if (actionType is ESpeedActionType.Mixedtest or ESpeedActionType.FastRealping)
        {
            if (actionType == ESpeedActionType.FastRealping)
            {
                actionType = ESpeedActionType.Realping;
            }

            lstSelected = JsonUtils.Deserialize<List<ProfileItem>>(JsonUtils.Serialize(
                ProfileItems.Where(t => !t.IsConnectionCondition).OrderBy(t => t.Sort)));
        }
        else
        {
            lstSelected = await GetProfileItems(false);
        }

        if (lstSelected is null || lstSelected.Count <= 0)
        {
            return;
        }

        _speedtestService ??= new SpeedtestService(_config, async (SpeedTestResult result) =>
        {
            RxSchedulers.MainThreadScheduler.Schedule(() =>
            {
                _ = SetSpeedTestResult(result);
            });
            await Task.CompletedTask;
        });
        _speedtestService?.RunLoop(actionType, lstSelected);
    }

    private async Task<bool> RunSelectedConnectionConditionTestAsync()
    {
        var selected = SelectedProfile;
        if (selected is null || (!selected.IsConnectionCondition && selected.ConfigType != EConfigType.SlipNet))
        {
            return false;
        }

        var node = await AppManager.Instance.GetProfileItem(GetProfileIndexId(selected));
        if (node is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return true;
        }

        var strategyId = selected.IsConnectionCondition
            ? selected.ConnectionStrategyId
            : ConnectionLabManager.GetActiveStrategyId(node, _config);
        var targetRow = selected.IsConnectionCondition
            ? selected
            : ProfileItems.FirstOrDefault(x => x.IsConnectionCondition
                && x.ParentIndexId == node.IndexId
                && x.ConnectionStrategyId == strategyId);

        var progress = new Progress<ConnectionLabProgressUpdate>(update =>
        {
            if (targetRow is not null)
            {
                var status = ApplySmartTestProgressToRow(
                    targetRow,
                    update,
                    CoreManager.Instance.IsRouteRunning(targetRow.ParentIndexId, targetRow.ConnectionStrategyId));
                if (!status.IsNullOrEmpty())
                {
                    SmartTestStatus = status;
                }
            }
        });

        try
        {
            var nodeDisplayName = node.ConfigType == EConfigType.SlipNet
                ? SlipNetFmt.GetDisplayName(node.Address, node.Remarks)
                : node.Remarks;
            SmartTestStatus = $"Testing {nodeDisplayName} · {selected.ConnectionStrategyName}";
            var result = await ConnectionLabManager.Instance.RunPairAsync(node, strategyId, CancellationToken.None, progress);
            if (!selected.IsConnectionCondition)
            {
                selected.Delay = (int)Math.Min(int.MaxValue, result.ElapsedMs);
                selected.DelayVal = result.Status == BypassTestStatus.Pass
                    ? result.ElapsedMs.ToString()
                    : $"{result.Status.ToString().ToUpperInvariant()} · {result.ElapsedMs} ms";
                selected.IpInfo = result.Evidence;
            }
            SmartTestStatus = $"{nodeDisplayName} · {result.StrategyName} · {result.Status.ToString().ToUpperInvariant()} · {result.ElapsedMs} ms";
        }
        catch (OperationCanceledException)
        {
            SmartTestStatus = "Connection test cancelled.";
        }
        return true;
    }

    public void ServerSpeedtestStop()
    {
        CancelSmartTest();
        _speedtestService?.ExitLoop();
    }

    private async Task Export2ClientConfigAsync(bool blClipboard)
    {
        var item = await AppManager.Instance.GetProfileItem(GetProfileIndexId(SelectedProfile));
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }

        var (context, validatorResult) = await CoreConfigContextBuilder.Build(_config, item);
        if (NoticeManager.Instance.NotifyValidatorResult(validatorResult) && !validatorResult.Success)
        {
            return;
        }

        if (blClipboard)
        {
            var result = await CoreConfigHandler.GenerateClientConfig(context, null);
            if (result.Success != true)
            {
                NoticeManager.Instance.Enqueue(result.Msg);
            }
            else
            {
                await SetClipboardDataInteraction.HandleSafe((string)result.Data);
                NoticeManager.Instance.SendMessage(ResUI.OperationSuccess);
            }
        }
        else
        {
            await SaveFileDialogInteraction.HandleSafe(item);
        }
    }

    public async Task Export2ClientConfigResult(string fileName, ProfileItem item)
    {
        if (fileName.IsNullOrEmpty())
        {
            return;
        }
        var (context, validatorResult) = await CoreConfigContextBuilder.Build(_config, item);
        if (NoticeManager.Instance.NotifyValidatorResult(validatorResult) && !validatorResult.Success)
        {
            return;
        }
        var result = await CoreConfigHandler.GenerateClientConfig(context, fileName);
        if (result.Success != true)
        {
            NoticeManager.Instance.Enqueue(result.Msg);
        }
        else
        {
            NoticeManager.Instance.SendMessageAndEnqueue(string.Format(ResUI.SaveClientConfigurationIn, fileName));
        }
    }

    public async Task Export2ShareUrlAsync(bool blEncode)
    {
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }

        StringBuilder sb = new();
        foreach (var it in lstSelected)
        {
            var url = FmtHandler.GetShareUri(it);
            if (url.IsNullOrEmpty())
            {
                continue;
            }
            sb.Append(url);
            sb.AppendLine();
        }
        if (sb.Length > 0)
        {
            if (blEncode)
            {
                await SetClipboardDataInteraction.HandleSafe(Utils.Base64Encode(sb.ToString()));
            }
            else
            {
                await SetClipboardDataInteraction.HandleSafe(sb.ToString());
            }
            NoticeManager.Instance.SendMessage(ResUI.BatchExportURLSuccessfully);
        }
    }

    public async Task Export2InnerUrlAsync()
    {
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }

        var result = string.Empty;

        await Task.Run(() =>
        {
            result = InnerFmt.ToUri(lstSelected);
        });

        if (!result.IsNullOrEmpty())
        {
            await SetClipboardDataInteraction.HandleSafe(result);
            NoticeManager.Instance.SendMessage(ResUI.BatchExportURLSuccessfully);
        }
        else
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
        }
    }

    #endregion Add Servers

    #region Subscription

    private async Task EditSubAsync(bool blNew)
    {
        SubItem item;
        if (blNew)
        {
            item = new();
        }
        else
        {
            item = await AppManager.Instance.GetSubItem(_config.SubIndexId);
            if (item is null)
            {
                return;
            }
        }
        var subEditViewModel = new SubEditViewModel(item);
        if (await AppManager.Instance.WindowDialog.ShowDialogAsync(subEditViewModel) == true)
        {
            await RefreshSubscriptions();
            await SubSelectedChangedAsync();
        }
    }

    private async Task DeleteSubAsync()
    {
        var item = await AppManager.Instance.GetSubItem(_config.SubIndexId);
        if (item is null)
        {
            return;
        }

        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }
        await ConfigHandler.DeleteSubItem(_config, item.Id);

        await RefreshSubscriptions();
        await SubSelectedChangedAsync();
    }

    #endregion Subscription
}
