using ServiceLib.ViewModels;

namespace ServiceLib.Tests.Manager;

public class ConnectionLabManagerTests
{
    [Test]
    public async Task Phase1Matrix_EligibleXrayProfilesExposeR4DirectFallbacksPlusTwoZapret()
    {
        var nodes = new[]
        {
            CreateNode("reality", nameof(ETransport.raw), Global.StreamSecurityReality),
            CreateNode("ws", nameof(ETransport.ws), Global.StreamSecurity),
            CreateNode("xhttp", nameof(ETransport.xhttp), Global.StreamSecurity)
        };

        foreach (var node in nodes)
        {
            var strategies = ConnectionLabManager.BuildPhase1Strategies(node);
            await strategies.Count.Should().BeEqualTo(6);
            var direct = strategies.Where(x => x.IsDirect).ToList();
            await direct.Count.Should().BeEqualTo(4);
            await direct.Select(x => x.StrategyId).Should().BeEquivalentTo(
            [
                ConnectionLabManager.DirectIpv4NormalStrategyId,
                ConnectionLabManager.DirectIpv6NormalStrategyId,
                ConnectionLabManager.DirectIpv4RouteOnlyStrategyId,
                ConnectionLabManager.DirectIpv6RouteOnlyStrategyId
            ]);
            await strategies.Select(x => x.StrategyId).Should().Contain(BypassProfileManager.ZapretTlsGenericProfileId);
            await strategies.Select(x => x.StrategyId).Should().Contain(BypassProfileManager.ZapretTlsWsProfileId);
        }
    }

    [Test]
    public async Task Matrix_DomainResolverCapabilityComesFromActualEditableTargetsNotServerAddressKind()
    {
        var ipTlsWs = CreateNode("ip-tls-ws", nameof(ETransport.ws), Global.StreamSecurity);
        ipTlsWs.Address = "95.182.89.248";
        ipTlsWs.Sni = "origin.example.com";
        ipTlsWs.SetTransportExtra(ipTlsWs.GetTransportExtra() with { Host = "front.example.com" });

        var ipRealityRaw = CreateNode("ip-reality-raw", nameof(ETransport.raw), Global.StreamSecurityReality);
        ipRealityRaw.Address = "95.182.89.248";
        ipRealityRaw.Sni = "reality.example.com";

        var ipRealityWs = CreateNode("ip-reality-ws", nameof(ETransport.ws), Global.StreamSecurityReality);
        ipRealityWs.Address = "95.182.89.248";
        ipRealityWs.SetTransportExtra(ipRealityWs.GetTransportExtra() with { Host = "front.example.com" });

        var matrix = ConnectionLabManager.Instance.BuildMatrix([ipTlsWs, ipRealityRaw, ipRealityWs]);

        await matrix.Single(x => x.NodeId == ipTlsWs.IndexId).CanResolveDomains.Should().BeTrue();
        await matrix.Single(x => x.NodeId == ipRealityRaw.IndexId).CanResolveDomains.Should().BeFalse();
        await matrix.Single(x => x.NodeId == ipRealityWs.IndexId).CanResolveDomains.Should().BeTrue();
    }

    [Test]
    public async Task Phase1Matrix_XrayDirectRestoresExactR4RouteOnlyIpv6Surface()
    {
        var node = CreateNode("node", nameof(ETransport.ws), Global.StreamSecurity);
        var direct = ConnectionLabManager.BuildPhase1Strategies(node).Where(x => x.IsDirect).ToList();

        await direct.Count.Should().BeEqualTo(4);
        await direct.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4NormalStrategyId).RouteOnly.Should().BeFalse();
        await direct.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4NormalStrategyId).EnableIPv6Address.Should().BeFalse();
        await direct.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv6NormalStrategyId).RouteOnly.Should().BeFalse();
        await direct.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv6NormalStrategyId).EnableIPv6Address.Should().BeTrue();
        await direct.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4RouteOnlyStrategyId).RouteOnly.Should().BeTrue();
        await direct.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4RouteOnlyStrategyId).EnableIPv6Address.Should().BeFalse();
        await direct.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv6RouteOnlyStrategyId).RouteOnly.Should().BeTrue();
        await direct.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv6RouteOnlyStrategyId).EnableIPv6Address.Should().BeTrue();
    }

    [Test]
    public async Task Phase1Matrix_SlipNetGetsNativeOnly()
    {
        var node = new ProfileItem
        {
            IndexId = "slip",
            Remarks = "SlipNet",
            ConfigType = EConfigType.SlipNet,
            Address = "slipnet://opaque",
            Port = 0
        };

        var strategies = ConnectionLabManager.BuildPhase1Strategies(node);

        await strategies.Count.Should().BeEqualTo(1);
        await strategies[0].StrategyId.Should().BeEqualTo(ConnectionLabManager.SlipNetNativeStrategyId);
        await strategies[0].IsSlipNetNative.Should().BeTrue();
    }

    [Test]
    public async Task SingBox_DoesNotExposeXrayOnlyRouteOnlyVariants()
    {
        var node = CreateNode("singbox", nameof(ETransport.ws), Global.StreamSecurity);
        node.CoreType = ECoreType.sing_box;

        var direct = ConnectionLabManager.BuildPhase1Strategies(node).Where(x => x.IsDirect).ToList();

        await direct.Count.Should().BeEqualTo(1);
        await direct[0].StrategyId.Should().BeEqualTo(ConnectionLabManager.DirectIpv4NormalStrategyId);
        await direct[0].RouteOnly.Should().BeFalse();
        await direct[0].EnableIPv6Address.Should().BeFalse();
        await direct.Select(x => x.StrategyId).Should().NotContain(ConnectionLabManager.DirectIpv4RouteOnlyStrategyId);
        await direct.Select(x => x.StrategyId).Should().NotContain(ConnectionLabManager.DirectIpv6RouteOnlyStrategyId);
    }

    [Test]
    public async Task Phase1Matrix_NonZapretXrayTransportStillKeepsFourDirectFallbacks()
    {
        var node = CreateNode("kcp", nameof(ETransport.kcp), Global.StreamSecurity);

        var strategies = ConnectionLabManager.BuildPhase1Strategies(node);

        await strategies.Count.Should().BeEqualTo(4);
        await strategies.All(x => x.IsDirect).Should().BeTrue();
        await strategies.Select(x => x.StrategyId).Should().Contain(ConnectionLabManager.DirectIpv4RouteOnlyStrategyId);
        await strategies.Select(x => x.StrategyId).Should().Contain(ConnectionLabManager.DirectIpv6RouteOnlyStrategyId);
    }

    [Test]
    public async Task DirectVariant_TestConfigCloneDoesNotMutateSource()
    {
        var source = CreateConfig(routeOnly: false, ipv6: false);
        var node = CreateNode("node", nameof(ETransport.ws), Global.StreamSecurity);
        var variant = ConnectionLabManager.BuildPhase1Strategies(node)
            .Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4RouteOnlyStrategyId);

        var clone = ConnectionLabManager.BuildConfigForStrategy(source, variant);

        await source.Inbound[0].RouteOnly.Should().BeFalse();
        await source.TunModeItem.EnableIPv6Address.Should().BeFalse();
        await clone.Inbound[0].RouteOnly.Should().BeTrue();
        await clone.TunModeItem.EnableIPv6Address.Should().BeFalse();
    }

    [Test]
    public async Task DirectVariant_ActivationSettingsApplyToCurrentConfig()
    {
        var config = CreateConfig(routeOnly: false, ipv6: true);
        var node = CreateNode("node", nameof(ETransport.ws), Global.StreamSecurity);
        var variant = ConnectionLabManager.BuildPhase1Strategies(node)
            .Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4RouteOnlyStrategyId);

        ConnectionLabManager.ApplyDirectSettings(config, variant);

        await config.Inbound[0].RouteOnly.Should().BeTrue();
        await config.TunModeItem.EnableIPv6Address.Should().BeFalse();
    }

    [Test]
    public async Task ZapretStrategy_DoesNotRewritePersistedDirectFlags()
    {
        var config = CreateConfig(routeOnly: false, ipv6: true);
        var node = CreateNode("node", nameof(ETransport.ws), Global.StreamSecurity);
        var zapret = ConnectionLabManager.BuildPhase1Strategies(node)
            .Single(x => x.StrategyId == BypassProfileManager.ZapretTlsGenericProfileId);

        var candidate = ConnectionLabManager.BuildConfigForStrategy(config, zapret);

        await config.Inbound[0].RouteOnly.Should().BeFalse();
        await config.TunModeItem.EnableIPv6Address.Should().BeTrue();
        await candidate.Inbound[0].RouteOnly.Should().BeFalse();
        await candidate.TunModeItem.EnableIPv6Address.Should().BeTrue();
    }

    [Test]
    public async Task PairResult_IsScopedToExactConfigAndCondition()
    {
        var first = CreateNode("first", nameof(ETransport.ws), Global.StreamSecurity);
        var second = CreateNode("second", nameof(ETransport.ws), Global.StreamSecurity);
        var pair = new ConnectionLabPairResult(
            first.IndexId,
            first.Remarks,
            ConnectionLabManager.DirectIpv4RouteOnlyStrategyId,
            "Direct baseline",
            BypassTestStatus.Pass,
            321,
            "pass",
            DateTimeOffset.UtcNow);

        var matrix = ConnectionLabManager.BuildMatrix(
            new[] { first, second },
            new Dictionary<string, ConnectionLabPairResult>
            {
                [pair.PairKey] = pair
            });

        var firstMatch = matrix[0].Strategies.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4RouteOnlyStrategyId);
        var firstOther = matrix[0].Strategies.Single(x => x.StrategyId == BypassProfileManager.ZapretTlsGenericProfileId);
        var secondMatch = matrix[1].Strategies.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4RouteOnlyStrategyId);

        await firstMatch.Status.Should().BeEqualTo(BypassTestStatus.Pass);
        await firstMatch.ElapsedMs.Should().BeEqualTo(321);
        await firstMatch.IsBest.Should().BeTrue();
        await firstOther.Status.Should().BeNull();
        await secondMatch.Status.Should().BeNull();
    }

    [Test]
    public async Task Matrix_IsDynamicAndDoesNotAssumeSeedCount()
    {
        var nodes = Enumerable.Range(1, 17)
            .Select(i => CreateNode($"node-{i}", nameof(ETransport.ws), Global.StreamSecurity))
            .ToList();

        var matrix = ConnectionLabManager.BuildMatrix(nodes, null);

        await matrix.Count.Should().BeEqualTo(17);
        await matrix.All(x => x.Strategies.Count == 6).Should().BeTrue();
    }

    [Test]
    public async Task MainGridConditionRow_IsSyntheticAndKeepsExactPairIdentity()
    {
        var parent = new ProfileItemModel
        {
            IndexId = "parent-1",
            ConfigType = EConfigType.VLESS,
            Remarks = "Parent",
            Port = 443,
            Sort = 7
        };
        var strategy = new ConnectionLabStrategyItem
        {
            NodeId = parent.IndexId,
            StrategyId = ConnectionLabManager.DirectIpv4RouteOnlyStrategyId,
            StrategyName = "Direct · IPv4 · Route-only",
            IsDirect = true,
            RouteOnly = true,
            EnableIPv6Address = false,
            Status = BypassTestStatus.Pass,
            ElapsedMs = 123,
            Evidence = "diagnostic text is not presentation authority",
            ResultStage = ConnectionLabResultStage.NormalEgress,
            Reason = "Connection verified now",
            ProbeTarget = ConnectionLabProbeTarget.Normal,
            IsBest = true
        };

        var row = ProfilesViewModel.CreateConditionRow(parent, strategy);

        await row.IsConnectionCondition.Should().BeTrue();
        await row.ParentIndexId.Should().BeEqualTo(parent.IndexId);
        await row.ConnectionStrategyId.Should().BeEqualTo(strategy.StrategyId);
        await row.IndexId.Should().NotBeEqualTo(parent.IndexId);
        await row.ConnectionState.Should().BeEqualTo("PASS");
        await row.DelayVal.Should().BeEqualTo("Normal 123 ms");
        await row.ConnectionStage.Should().BeEqualTo("Normal egress verified");
        await row.ConnectionReason.Should().BeEqualTo("Connection verified now");
        await row.SpeedVal.Should().BeEqualTo("BEST");
        await row.ConfigTypeDisplay.Should().BeEqualTo(string.Empty);
        await row.PortDisplay.Should().BeEqualTo(string.Empty);
    }

    [Test]
    public async Task ConditionRow_BehavesLikeVirtualConfigAndCanOwnActiveState()
    {
        var parent = new ProfileItemModel
        {
            IndexId = "parent-virtual",
            ConfigType = EConfigType.VLESS,
            Remarks = "Parent",
            Port = 443
        };
        var strategy = new ConnectionLabStrategyItem
        {
            NodeId = parent.IndexId,
            StrategyId = ConnectionLabManager.DirectIpv4NormalStrategyId,
            StrategyName = "Direct · IPv6 off · Normal",
            IsDirect = true,
            RouteOnly = false,
            EnableIPv6Address = false
        };

        var child = ProfilesViewModel.CreateConditionRow(parent, strategy, true);

        await child.IsConnectionCondition.Should().BeTrue();
        await child.IsActive.Should().BeTrue();
        await ProfilesViewModel.GetProfileIndexId(child).Should().BeEqualTo(parent.IndexId);
        await ProfilesViewModel.CanOperateProfile(child).Should().BeTrue();
    }

    [Test]
    public async Task ActiveLiveCondition_OverridesStaleTestPresentationButRetainsTestTruth()
    {
        var parent = new ProfileItemModel
        {
            IndexId = "slip-parent",
            ConfigType = EConfigType.SlipNet,
            Remarks = "SlipNet"
        };
        var strategy = new ConnectionLabStrategyItem
        {
            NodeId = parent.IndexId,
            StrategyId = ConnectionLabManager.SlipNetNativeStrategyId,
            StrategyName = "SlipNet · Native",
            IsSlipNetNative = true,
            Status = BypassTestStatus.Error,
            ElapsedMs = 31,
            ResultStage = ConnectionLabResultStage.Runtime,
            FailureCategory = ConnectionLabFailureCategory.Runtime,
            Reason = "Old Smart Test failed.",
            Evidence = "old diagnostic evidence",
            ProbeTarget = ConnectionLabProbeTarget.Normal
        };

        var row = ProfilesViewModel.CreateConditionRow(parent, strategy, isActive: true, isLiveRunning: true);

        await row.ConnectionState.Should().BeEqualTo("CONNECTED");
        await row.ConnectionStage.Should().BeEqualTo("Active route");
        await row.LastTestState.Should().BeEqualTo("ERROR");
        await row.LastTestReason.Should().BeEqualTo("Old Smart Test failed.");
        await row.ConnectionEvidence.Should().BeEqualTo("old diagnostic evidence");
        await row.DelayVal.Should().BeEqualTo("Normal 31 ms");
    }

    [Test]
    public async Task ActiveSelectedCondition_WhenCoreIsNotRunning_DoesNotClaimConnected()
    {
        var parent = new ProfileItemModel { IndexId = "parent", Remarks = "Parent" };
        var strategy = new ConnectionLabStrategyItem
        {
            NodeId = parent.IndexId,
            StrategyId = "strategy",
            StrategyName = "Strategy",
            Status = BypassTestStatus.Pass
        };

        var row = ProfilesViewModel.CreateConditionRow(parent, strategy, isActive: true, isLiveRunning: false);

        await row.ConnectionState.Should().BeEqualTo("SELECTED");
        await row.ConnectionStage.Should().BeEqualTo("Selected route");
        await row.LastTestState.Should().BeEqualTo("PASS");
    }

    [Test]
    public async Task LiveActiveCondition_PreservesVisibleStateWhileSmartTestUpdatesDiagnosticTruth()
    {
        var row = new ProfileItemModel
        {
            IsConnectionCondition = true,
            IsActive = true,
            ParentIndexId = "node",
            ConnectionStrategyId = "strategy",
            ConnectionState = "CONNECTED",
            ConnectionStage = "Active route",
            ConnectionReason = "Selected route is running."
        };

        _ = ProfilesViewModel.ApplySmartTestProgressToRow(row, new(
            "node", "strategy", ConnectionLabProgressState.Testing, 0, 1, Stage: "Probing"), preserveLiveState: true);
        await row.ConnectionState.Should().BeEqualTo("CONNECTED");
        await row.LastTestState.Should().BeEqualTo("TESTING");

        var result = new ConnectionLabPairResult(
            "node", "Node", "strategy", "Strategy", BypassTestStatus.Fail, 55, "failed evidence", DateTimeOffset.UtcNow,
            ConnectionLabResultStage.NormalEgress, ConnectionLabFailureCategory.Egress,
            "Probe failed", ConnectionLabProbeTarget.Normal);
        _ = ProfilesViewModel.ApplySmartTestProgressToRow(row, new(
            "node", "strategy", ConnectionLabProgressState.Completed, 1, 1, result), preserveLiveState: true);

        await row.ConnectionState.Should().BeEqualTo("CONNECTED");
        await row.ConnectionStage.Should().BeEqualTo("Active route");
        await row.LastTestState.Should().BeEqualTo("FAIL");
        await row.LastTestReason.Should().BeEqualTo("Probe failed");
        await row.ConnectionEvidence.Should().BeEqualTo("failed evidence");
        await row.DelayVal.Should().BeEqualTo("Normal 55 ms");
    }

    [Test]
    public async Task ActiveChild_WithObservedProxyTraffic_IsConnectedEvenIfRuntimeTrackerIsStale()
    {
        var parent = new ProfileItemModel { IndexId = "node", TotalDown = "old" };
        var child = new ProfileItemModel
        {
            IsConnectionCondition = true,
            IsActive = true,
            ParentIndexId = "node",
            ConnectionStrategyId = ConnectionLabManager.SlipNetNativeStrategyId,
            ConnectionState = "ERROR",
            LastTestState = "ERROR",
            LastTestReason = "Historical Smart Test failure"
        };
        var update = new ServerSpeedItem
        {
            IndexId = "node",
            ProxyUp = 64,
            ProxyDown = 128,
            TodayDown = 2048,
            TotalDown = 8192
        };

        ProfilesViewModel.ApplyStatisticsToLogicalOwner([parent, child], update, liveRunning: false);

        await child.ConnectionState.Should().BeEqualTo("CONNECTED");
        await child.ConnectionStage.Should().BeEqualTo("Live traffic");
        await child.ConnectionReason.Should().BeEqualTo("Active route is carrying proxy traffic.");
        await child.LastTestState.Should().BeEqualTo("ERROR");
        await child.LastTestReason.Should().BeEqualTo("Historical Smart Test failure");
        await child.TotalDown.Should().BeEqualTo(Utils.HumanFy(8192));
        await parent.TotalDown.Should().BeEqualTo(string.Empty);
    }

    [Test]
    public async Task Statistics_AreDisplayedOnActiveLogicalChildAndLiveTrafficMarksConnected()
    {
        var parent = new ProfileItemModel
        {
            IndexId = "node",
            TodayDown = "old",
            TodayUp = "old",
            TotalDown = "old",
            TotalUp = "old"
        };
        var child = new ProfileItemModel
        {
            IndexId = "condition:node:slipnet",
            IsConnectionCondition = true,
            IsActive = true,
            ParentIndexId = "node",
            ConnectionStrategyId = ConnectionLabManager.SlipNetNativeStrategyId,
            ConnectionState = "CONNECTED"
        };
        var update = new ServerSpeedItem
        {
            IndexId = "node",
            ProxyUp = 100,
            ProxyDown = 200,
            TodayUp = 1024,
            TodayDown = 2048,
            TotalUp = 4096,
            TotalDown = 8192
        };

        var owner = ProfilesViewModel.ApplyStatisticsToLogicalOwner([parent, child], update, liveRunning: true);

        await ReferenceEquals(owner, child).Should().BeTrue();
        await child.TodayUp.Should().BeEqualTo(Utils.HumanFy(1024));
        await child.TodayDown.Should().BeEqualTo(Utils.HumanFy(2048));
        await child.TotalUp.Should().BeEqualTo(Utils.HumanFy(4096));
        await child.TotalDown.Should().BeEqualTo(Utils.HumanFy(8192));
        await child.ConnectionState.Should().BeEqualTo("CONNECTED");
        await child.ConnectionStage.Should().BeEqualTo("Live traffic");
        await parent.TodayUp.Should().BeEqualTo(string.Empty);
        await parent.TodayDown.Should().BeEqualTo(string.Empty);
        await parent.TotalUp.Should().BeEqualTo(string.Empty);
        await parent.TotalDown.Should().BeEqualTo(string.Empty);
    }

    [Test]
    public async Task Statistics_RemainOnParentWhenNoLogicalChildIsActive()
    {
        var parent = new ProfileItemModel { IndexId = "node" };
        var child = new ProfileItemModel
        {
            IsConnectionCondition = true,
            IsActive = false,
            ParentIndexId = "node"
        };
        var update = new ServerSpeedItem
        {
            IndexId = "node",
            ProxyUp = 1,
            TodayDown = 2048,
            TotalDown = 4096
        };

        var owner = ProfilesViewModel.ApplyStatisticsToLogicalOwner([parent, child], update, liveRunning: true);

        await ReferenceEquals(owner, parent).Should().BeTrue();
        await parent.TodayDown.Should().BeEqualTo(Utils.HumanFy(2048));
        await child.TodayDown.IsNullOrEmpty().Should().BeTrue();
    }

    [Test]
    public async Task RuntimeStop_ClearsConnectedWithoutErasingLastTestOrTraffic()
    {
        var row = new ProfileItemModel
        {
            IsConnectionCondition = true,
            IsActive = true,
            ConnectionState = "CONNECTED",
            ConnectionStage = "Live traffic",
            LastTestState = "ERROR",
            LastTestStage = "Runtime",
            LastTestReason = "Previous isolated probe failed",
            ConnectionEvidence = "retained diagnostic",
            TotalDown = "8 KB"
        };

        ProfilesViewModel.ApplyRuntimeStateToRow(row, liveRunning: false);

        await row.ConnectionState.Should().BeEqualTo("SELECTED");
        await row.ConnectionStage.Should().BeEqualTo("Selected route");
        await row.LastTestState.Should().BeEqualTo("ERROR");
        await row.ConnectionEvidence.Should().BeEqualTo("retained diagnostic");
        await row.TotalDown.Should().BeEqualTo("8 KB");
    }

    [Test]
    public async Task TrafficOwnership_SurvivesRefreshAndIdleUpdate()
    {
        var parent = new ProfileItemModel { IndexId = "node", TotalDown = "8 KB" };
        var child = ProfilesViewModel.CreateConditionRow(parent, new ConnectionLabStrategyItem
        {
            NodeId = "node",
            StrategyId = "slipnet",
            StrategyName = "SlipNet Native",
            Status = BypassTestStatus.Error
        }, isActive: true, isLiveRunning: true);

        ProfilesViewModel.MoveTrafficDisplay(parent, child);
        await child.TotalDown.Should().BeEqualTo("8 KB");
        await parent.TotalDown.Should().BeEqualTo(string.Empty);
        await child.ConnectionState.Should().BeEqualTo("CONNECTED");

        ProfilesViewModel.ApplyStatisticsToLogicalOwner([parent, child], new ServerSpeedItem
        {
            IndexId = "node",
            TotalDown = 8192
        }, liveRunning: false);
        await child.TotalDown.Should().BeEqualTo(Utils.HumanFy(8192));
        await child.ConnectionState.Should().BeEqualTo("SELECTED");
        await parent.TotalDown.Should().BeEqualTo(string.Empty);
    }

    [Test]
    public async Task NonActiveCondition_RestoresOwnLastTestState()
    {
        var row = new ProfileItemModel
        {
            IsConnectionCondition = true,
            IsActive = false,
            ConnectionState = "CONNECTED",
            LastTestState = "FAIL",
            LastTestStage = "Normal egress",
            LastTestReason = "HTTP 403"
        };

        ProfilesViewModel.ApplyRuntimeStateToRow(row, liveRunning: true);
        await row.ConnectionState.Should().BeEqualTo("FAIL");
        await row.ConnectionStage.Should().BeEqualTo("Normal egress");
        await row.ConnectionReason.Should().BeEqualTo("HTTP 403");
    }

    [Test]
    public async Task ActiveStrategyId_TracksDirectFlagsAndSlipNetNative()
    {
        var node = CreateNode("node-active", nameof(ETransport.ws), Global.StreamSecurity);
        var config = CreateConfig(routeOnly: true, ipv6: false);
        BypassProfileManager.Instance.ClearPreferredProfileId(node.IndexId);

        await ConnectionLabManager.GetActiveStrategyId(node, config)
            .Should().BeEqualTo(ConnectionLabManager.DirectIpv4RouteOnlyStrategyId);

        var slip = new ProfileItem
        {
            IndexId = "slip-active",
            Remarks = "SlipNet",
            ConfigType = EConfigType.SlipNet,
            Address = "slipnet://opaque"
        };
        await ConnectionLabManager.GetActiveStrategyId(slip, config)
            .Should().BeEqualTo(ConnectionLabManager.SlipNetNativeStrategyId);
        await ConnectionLabManager.BuildPhase1Strategies(slip).Single().StrategyId
            .Should().BeEqualTo(ConnectionLabManager.SlipNetNativeStrategyId);
    }

    [Test]
    public async Task SetActive_AllowsParentAndEveryConditionRegardlessOfTestStatus()
    {
        var parent = new ProfileItemModel { IndexId = "node-1" };
        var failedCondition = new ProfileItemModel
        {
            IsConnectionCondition = true,
            ParentIndexId = "node-1",
            ConnectionStrategyId = "strategy-failed",
            ConnectionState = "FAIL"
        };
        var timeoutCondition = new ProfileItemModel
        {
            IsConnectionCondition = true,
            ParentIndexId = "node-1",
            ConnectionStrategyId = "strategy-timeout",
            ConnectionState = "TIMEOUT"
        };

        await ProfilesViewModel.CanActivateProfile(parent).Should().BeTrue();
        await ProfilesViewModel.CanActivateProfile(failedCondition).Should().BeTrue();
        await ProfilesViewModel.CanActivateProfile(timeoutCondition).Should().BeTrue();
        await ProfilesViewModel.CanActivateProfile(new ProfileItemModel
        {
            IsConnectionCondition = true,
            ParentIndexId = "node-1"
        }).Should().BeFalse();
    }

    [Test]
    public async Task SmartTestScheduler_ParallelizesDirectAndSafeZapretWavesButSerializesUnsafeState()
    {
        var node = CreateNode("node", nameof(ETransport.ws), Global.StreamSecurity);
        var strategies = ConnectionLabManager.BuildPhase1Strategies(node);
        var direct = strategies.Single(x => x.StrategyId == ConnectionLabManager.DirectIpv4RouteOnlyStrategyId);
        var zapret = strategies.Single(x => x.StrategyId == BypassProfileManager.ZapretTlsGenericProfileId);
        var slipNode = new ProfileItem
        {
            IndexId = "slip",
            Remarks = "SlipNet",
            ConfigType = EConfigType.SlipNet,
            Address = "slipnet://opaque"
        };
        var slip = ConnectionLabManager.BuildPhase1Strategies(slipNode).Single();
        var customNode = new ProfileItem
        {
            IndexId = "custom",
            Remarks = "Custom",
            ConfigType = EConfigType.Custom,
            CoreType = ECoreType.Xray
        };
        var customDirect = new ConnectionLabStrategyItem
        {
            NodeId = customNode.IndexId,
            StrategyId = ConnectionLabManager.DirectIpv4NormalStrategyId,
            IsDirect = true,
            RouteOnly = false,
            EnableIPv6Address = false
        };

        await ConnectionLabManager.CanRunParallelIsolated(node, direct).Should().BeTrue();
        await ConnectionLabManager.CanRunParallelIsolated(node, zapret).Should().BeFalse();
        await ConnectionLabManager.CanRunParallelZapretWave(node, zapret).Should().BeTrue();
        await ConnectionLabManager.CanRunParallelIsolated(slipNode, slip).Should().BeFalse();
        await ConnectionLabManager.CanRunParallelZapretWave(slipNode, slip).Should().BeFalse();
        await ConnectionLabManager.CanRunParallelIsolated(customNode, customDirect).Should().BeFalse();
        await ConnectionLabManager.CanRunParallelZapretWave(customNode, customDirect).Should().BeFalse();
    }

    [Test]
    public async Task CloudflareTunnelTargets_AreEditableListAndIndependentFromNormalRealPingTarget()
    {
        var config = CreateConfig(routeOnly: true, ipv6: false);
        config.SpeedTestItem.SpeedPingTestUrl = "https://normal.example.test/generate_204";
        config.SpeedTestItem.CloudflareTunnelTestTargets =
            "edge-a.example.test:7844; edge-b.example.test:443;edge-a.example.test:7844";

        var targets = ConnectionLabManager.ParseCloudflareTunnelTargets(
            config.SpeedTestItem.CloudflareTunnelTestTargets);

        await config.SpeedTestItem.SpeedPingTestUrl.Should().BeEqualTo(
            "https://normal.example.test/generate_204");
        await targets.Count.Should().BeEqualTo(2);
        await targets.Should().Contain(("edge-a.example.test", 7844));
        await targets.Should().Contain(("edge-b.example.test", 443));
    }


    [Test]
    public async Task V2AppFreshConfig_DefaultsToOwningSystemProxy()
    {
        await ConfigHandler.DefaultSystemProxyType.Should().BeEqualTo(ESysProxyType.ForcedChange);
        await Global.DefaultSocksPort.Should().BeEqualTo(10809);
    }

    [Test]
    public async Task SmartTestPerPairDeadConnectionTimeout_RemainsAtMostFiveSeconds()
    {
        await (ConnectionLabManager.PairTimeout <= TimeSpan.FromSeconds(5)).Should().BeTrue();
    }

    [Test]
    public async Task ConditionLatency_LabelsCloudflareAndNormalDistinctly()
    {
        await ProfilesViewModel.FormatConditionLatency(
            934,
            ConnectionLabProbeTarget.CloudflareTunnel)
            .Should().BeEqualTo("CF 934 ms");
        await ProfilesViewModel.FormatConditionLatency(
            250,
            ConnectionLabProbeTarget.Normal)
            .Should().BeEqualTo("Normal 250 ms");
    }


    [Test]
    public async Task ConditionPresentation_DoesNotParseDiagnosticEvidence()
    {
        var parent = new ProfileItemModel
        {
            IndexId = "parent-structured",
            ConfigType = EConfigType.VLESS,
            Remarks = "Parent",
            Port = 443
        };
        var strategy = new ConnectionLabStrategyItem
        {
            NodeId = parent.IndexId,
            StrategyId = ConnectionLabManager.DirectIpv4NormalStrategyId,
            StrategyName = "Direct",
            Status = BypassTestStatus.Fail,
            ElapsedMs = 12,
            Evidence = "Cloudflare 7844 Zapret2 SOCKS core config words that used to misclassify the row",
            ResultStage = ConnectionLabResultStage.NormalEgress,
            FailureCategory = ConnectionLabFailureCategory.Egress,
            Reason = "Validated HTTP response was not received.",
            ProbeTarget = ConnectionLabProbeTarget.Normal
        };

        var row = ProfilesViewModel.CreateConditionRow(parent, strategy);

        await row.ConnectionStage.Should().BeEqualTo("Normal egress verified");
        await row.ConnectionReason.Should().BeEqualTo("Validated HTTP response was not received.");
        await row.DelayVal.Should().BeEqualTo("Normal 12 ms");
    }

    [Test]
    public async Task StatusBarTrafficDisplay_KeepsLiveSpeedAndDownloadTotalsVisible()
    {
        var text = StatusBarViewModel.BuildProxyTrafficDisplay(
            up: 1024,
            down: 2048,
            todayDown: 4096,
            totalDown: 8192);

        await text.Should().Contain("/s↑");
        await text.Should().Contain("/s↓");
        await text.Should().Contain("Today ↓");
        await text.Should().Contain("Total ↓");
    }

    [Test]
    public async Task MainGridProgress_StartsAtTestingAndCompletesImmediately()
    {
        var row = new ProfileItemModel
        {
            IsConnectionCondition = true,
            ParentIndexId = "node",
            ConnectionStrategyId = "strategy",
            ConnectionStrategyName = "Direct test"
        };

        var testingStatus = ProfilesViewModel.ApplySmartTestProgressToRow(row, new(
            "node", "strategy", ConnectionLabProgressState.Testing, 0, 6, Stage: "Probing Normal egress"));
        await row.DelayVal.Should().BeEqualTo("—");
        await row.ConnectionStage.Should().BeEqualTo("Probing Normal egress");
        await testingStatus.Should().Contain("0/6");

        var result = new ConnectionLabPairResult(
            "node", "Node", "strategy", "Direct test", BypassTestStatus.Pass, 87, "ok", DateTimeOffset.UtcNow,
            ConnectionLabResultStage.NormalEgress, ConnectionLabFailureCategory.None,
            "Connection verified now", ConnectionLabProbeTarget.Normal);
        var completedStatus = ProfilesViewModel.ApplySmartTestProgressToRow(row, new(
            "node", "strategy", ConnectionLabProgressState.Completed, 1, 6, result));
        await row.DelayVal.Should().BeEqualTo("Normal 87 ms");
        await row.ConnectionStage.Should().BeEqualTo("Normal egress verified");
        await row.ConnectionReason.Should().BeEqualTo("Connection verified now");
        await row.ConnectionEvidence.Should().BeEqualTo("ok");
        await completedStatus.Should().Contain("1/6");
    }

    private static Config CreateConfig(bool routeOnly, bool ipv6)
    {
        return new Config
        {
            Inbound =
            [
                new InItem
                {
                    LocalPort = 10808,
                    Protocol = EInboundProtocol.socks.ToString(),
                    RouteOnly = routeOnly
                }
            ],
            TunModeItem = new TunModeItem
            {
                EnableIPv6Address = ipv6
            },
            SpeedTestItem = new SpeedTestItem
            {
                SpeedPingTestUrl = Global.SpeedPingTestUrls.First(),
                CloudflareTunnelTestTargets = Global.CloudflareTunnelTestTargetsDefault
            }
        };
    }

    private static ProfileItem CreateNode(string id, string network, string security)
    {
        return new ProfileItem
        {
            IndexId = id,
            Remarks = id,
            ConfigType = EConfigType.VLESS,
            CoreType = ECoreType.Xray,
            Address = "example.com",
            Port = 443,
            Password = "11111111-1111-1111-1111-111111111111",
            Network = network,
            StreamSecurity = security,
            Sni = "example.com"
        };
    }
}
