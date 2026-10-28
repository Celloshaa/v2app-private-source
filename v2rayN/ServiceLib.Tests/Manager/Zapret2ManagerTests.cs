namespace ServiceLib.Tests.Manager;

public class Zapret2ManagerTests
{
    [Test]
    public async Task GenericPresetArguments_MatchProvenContractExactly()
    {
        var args = Zapret2Manager.GetExactStrategyArguments(BypassProfileManager.ZapretTlsGenericProfileId);

        await args.Count.Should().BeEqualTo(2);
        await args[0].Should().BeEqualTo("--payload=tls_client_hello");
        await args[1].Should().BeEqualTo("--lua-desync=tcpseg:pos=0,midsld:ip_id=rnd:repeats=260");
    }

    [Test]
    public async Task WebSocketPresetArguments_MatchProvenContractExactly()
    {
        var args = Zapret2Manager.GetExactStrategyArguments(BypassProfileManager.ZapretTlsWsProfileId);

        await args.Count.Should().BeEqualTo(2);
        await args[0].Should().BeEqualTo("--payload=tls_client_hello");
        await args[1].Should().BeEqualTo("--lua-desync=tcpseg:pos=0,1:ip_id=rnd:repeats=260");
    }

    [Test]
    public async Task RawFilter_IsScopedToExactDestinationsAndPort()
    {
        var filter = Zapret2Manager.BuildRawFilter(["188.114.97.3", "188.114.96.3"], 443);

        await filter.Should().BeEqualTo("--wf-raw=(outbound&&tcp.DstPort==443&&(ip.DstAddr==188.114.97.3||ip.DstAddr==188.114.96.3))||(inbound&&tcp.SrcPort==443&&(ip.SrcAddr==188.114.97.3||ip.SrcAddr==188.114.96.3))");
    }

    [Test]
    public async Task DirectStart_UsesNoPacketHelper()
    {
        var node = new ProfileItem
        {
            IndexId = $"direct-{Guid.NewGuid():N}",
            Address = "127.0.0.1",
            Port = 443,
            Network = "raw",
            StreamSecurity = "reality"
        };

        BypassProfileManager.Instance.SetPreferredProfileId(node.IndexId, BypassProfileManager.DirectProfileId);
        var before = Process.GetProcessesByName("winws2").Select(p => p.Id).Order().ToArray();

        var result = await Zapret2Manager.Instance.StartForNodeAsync(node);

        var after = Process.GetProcessesByName("winws2").Select(p => p.Id).Order().ToArray();
        await result.Success.Should().BeTrue();
        await result.Message.Should().BeEqualTo("Bypass: Direct");
        await after.Should().BeEquivalentTo(before);
    }

    [Test]
    public async Task Direct_IsAlwaysCompatible()
    {
        var node = new ProfileItem
        {
            IndexId = "node",
            Address = "127.0.0.1",
            Port = 443,
            Network = "raw",
            StreamSecurity = "reality"
        };

        await BypassProfileManager.IsCompatible(node, BypassProfileManager.DirectProfileId).Should().BeTrue();
    }

    [Test]
    public async Task WebSocketPreset_RemainsAvailableAcrossEligibleTcpLikeNodes()
    {
        var rawTls = new ProfileItem
        {
            IndexId = "raw",
            Address = "example.com",
            Port = 443,
            Network = "raw",
            StreamSecurity = "tls"
        };
        var wsTls = new ProfileItem
        {
            IndexId = "ws",
            Address = "example.com",
            Port = 443,
            Network = "ws",
            StreamSecurity = "tls"
        };
        var kcpTls = new ProfileItem
        {
            IndexId = "kcp",
            Address = "example.com",
            Port = 443,
            Network = "kcp",
            StreamSecurity = "tls"
        };

        await BypassProfileManager.IsPhase1ZapretEligibleNode(rawTls).Should().BeTrue();
        await BypassProfileManager.IsPhase1ZapretEligibleNode(wsTls).Should().BeTrue();
        await BypassProfileManager.IsPhase1ZapretEligibleNode(kcpTls).Should().BeFalse();
        await Zapret2ProfileManager.GetBuiltInProfiles()
            .Any(x => x.Id == BypassProfileManager.ZapretTlsWsProfileId)
            .Should().BeTrue();
    }
}

