namespace ServiceLib.Tests.Manager;

public class CoreManagerTests
{
    [Test]
    public async Task UpdateFunc_WithoutCallback_ShouldComplete()
    {
        var manager = new CoreManager();
        var method = typeof(CoreManager).GetMethod(
            "UpdateFunc",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("CoreManager.UpdateFunc was not found.");

        var task = method.Invoke(manager, [false, "isolated-test-no-callback"]) as Task
            ?? throw new InvalidOperationException("CoreManager.UpdateFunc did not return a Task.");

        await task;
        await task.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Test]
    [Arguments(BypassProfileManager.ZapretTlsGenericProfileId)]
    [Arguments(BypassProfileManager.ZapretTlsWsProfileId)]
    public async Task StableProductZapretOnXhttp_UsesRuntimeOnlyRouteOnlyOff(string profileId)
    {
        var config = CreateRuntimePolicyConfig(routeOnly: true, ipv6: true);
        var context = CreateRuntimePolicyContext(config, nameof(ETransport.xhttp));

        var result = CoreManager.ApplyStableBypassRuntimePolicy(context, profileId);

        await result.AppConfig.Inbound[0].RouteOnly.Should().BeFalse();
        await result.AppConfig.TunModeItem.EnableIPv6Address.Should().BeFalse();
        await config.Inbound[0].RouteOnly.Should().BeTrue();
        await config.TunModeItem.EnableIPv6Address.Should().BeTrue();
    }

    [Test]
    public async Task StableProductZapretOnWs_KeepsGlobalRouteOnlyBaseline()
    {
        var config = CreateRuntimePolicyConfig(routeOnly: true, ipv6: false);
        var context = CreateRuntimePolicyContext(config, nameof(ETransport.ws));

        var result = CoreManager.ApplyStableBypassRuntimePolicy(
            context,
            BypassProfileManager.ZapretTlsWsProfileId);

        await result.AppConfig.Inbound[0].RouteOnly.Should().BeTrue();
        await result.AppConfig.TunModeItem.EnableIPv6Address.Should().BeFalse();
    }

    [Test]
    [Arguments("03-cdn-ws-domain", "seed03.example", 2048)]
    [Arguments("10-true-fronting-ws", "seed10.example", 2048)]
    [Arguments("11-cdn-ws-v6-origin", "seed11.example", 2560)]
    public async Task PrivateWsDefaults_ApplyEarlyDataByStableIdentityAfterRename(
        string seedRemark,
        string host,
        int expectedEarlyData)
    {
        var seedLine = $"vless://22222222-2222-2222-2222-222222222222@{host}:443?encryption=none&security=tls&sni={host}&fp=chrome&type=ws&host={host}&path=%2Fws%3Ffoo%3Dbar#{seedRemark}";
        var policies = PrivateDefaultRuntimePolicyManager.BuildWsEarlyDataPolicies([seedLine]);
        var node = FmtHandler.ResolveConfig(seedLine, out _)!;
        node.Remarks = "user-renamed-profile";

        var runtimeNode = CoreManager.ApplyStableRuntimeNodePolicy(node, policies);

        await runtimeNode.GetTransportExtra().Path.Should().BeEqualTo($"/ws?foo=bar&ed={expectedEarlyData}");
        await node.GetTransportExtra().Path.Should().BeEqualTo("/ws?foo=bar");
    }

    [Test]
    public async Task EarlyDataRuntimePath_ReplacesExistingEdWithoutDuplicatingIt()
    {
        var result = CoreManager.ApplyEarlyDataToPath("/ws?foo=bar&ed=1024&x=1", 2048);

        await result.Should().BeEqualTo("/ws?foo=bar&x=1&ed=2048");
    }

    [Test]
    public async Task UnrelatedWsProfile_DoesNotReceivePrivateEarlyDataPolicy()
    {
        var context = CreateRuntimePolicyContext(
            CreateRuntimePolicyConfig(routeOnly: true, ipv6: false),
            nameof(ETransport.ws));
        context.Node.Remarks = "custom-ws";
        context.Node.SetTransportExtra(new TransportExtraItem { Path = "/custom" });

        var result = CoreManager.ApplyStableBypassRuntimePolicy(
            context,
            BypassProfileManager.ZapretTlsWsProfileId);

        await ReferenceEquals(result.Node, context.Node).Should().BeTrue();
        await result.Node.GetTransportExtra().Path.Should().BeEqualTo("/custom");
    }

    [Test]
    public async Task CustomZapretOnXhttp_DoesNotReceiveStablePresetException()
    {
        var config = CreateRuntimePolicyConfig(routeOnly: true, ipv6: false);
        var context = CreateRuntimePolicyContext(config, nameof(ETransport.xhttp));

        var result = CoreManager.ApplyStableBypassRuntimePolicy(context, "custom:zapret2:xhttp");

        await result.AppConfig.Inbound[0].RouteOnly.Should().BeTrue();
        await result.AppConfig.TunModeItem.EnableIPv6Address.Should().BeFalse();
    }

    [Test]
    [Arguments(ECoreType.sing_box)]
    [Arguments(ECoreType.mihomo)]
    [Arguments(ECoreType.Xray)]
    public async Task ShouldRunAsSudo_TunLaunchOnNonWindows_RequiresElevation(ECoreType coreType)
    {
        await CoreManager.ShouldRunAsSudo(isTunLaunch: true, coreType, isNonWindows: true).Should().BeTrue();
    }

    [Test]
    public async Task ShouldRunAsSudo_NonTunLaunch_ShouldNotElevate()
    {
        // Regression guard for the macOS TUN failure: the elevation decision must follow
        // the context snapshot that generated the config. A launch whose snapshot has TUN
        // disabled must never elevate, and a launch whose snapshot has TUN enabled must
        // elevate regardless of later changes to the live config.
        await CoreManager.ShouldRunAsSudo(isTunLaunch: false, ECoreType.sing_box, isNonWindows: true).Should().BeFalse();
        await CoreManager.ShouldRunAsSudo(isTunLaunch: false, ECoreType.Xray, isNonWindows: true).Should().BeFalse();
    }

    [Test]
    public async Task ShouldRunAsSudo_OnWindows_ShouldNotElevate()
    {
        await CoreManager.ShouldRunAsSudo(isTunLaunch: true, ECoreType.sing_box, isNonWindows: false).Should().BeFalse();
    }

    private static Config CreateRuntimePolicyConfig(bool routeOnly, bool ipv6)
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
            }
        };
    }

    private static CoreConfigContext CreateRuntimePolicyContext(Config config, string network)
    {
        return new CoreConfigContext
        {
            Node = new ProfileItem
            {
                IndexId = "runtime-policy",
                Remarks = "runtime-policy",
                ConfigType = EConfigType.VLESS,
                CoreType = ECoreType.Xray,
                Address = "example.com",
                Port = 443,
                Password = "11111111-1111-1111-1111-111111111111",
                Network = network,
                StreamSecurity = Global.StreamSecurity,
                Sni = "example.com"
            },
            RunCoreType = ECoreType.Xray,
            AppConfig = config
        };
    }

    [Test]
    [Arguments(ECoreType.v2fly)]
    [Arguments(ECoreType.hysteria)]
    [Arguments(null)]
    public async Task ShouldRunAsSudo_UnsupportedCoreType_ShouldNotElevate(ECoreType? coreType)
    {
        await CoreManager.ShouldRunAsSudo(isTunLaunch: true, coreType, isNonWindows: true).Should().BeFalse();
    }
}
