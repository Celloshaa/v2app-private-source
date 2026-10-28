namespace ServiceLib.Tests.Manager;

public class Zapret2ProfileManagerTests
{
    [Test]
    public async Task CustomProfile_RoundTripsThroughPersistenceAndExport()
    {
        var root = Path.Combine(Path.GetTempPath(), $"v2app-p5-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var file1 = Path.Combine(root, "profiles-a.json");
        var file2 = Path.Combine(root, "profiles-b.json");

        try
        {
            var manager = new Zapret2ProfileManager(file1);
            var saved = manager.SaveCustomProfile(new Zapret2ProfileDefinition
            {
                Name = "Lab TLS",
                Payload = "tls_client_hello",
                L7 = "tls",
                Positions = "0,midsld",
                Repeats = 321,
                IpId = "rnd",
                PortMode = "fixed",
                FixedPort = 8443,
                AddressFamily = "dual",
                DestinationScope = "node",
                InterfaceName = "Ethernet"
            });

            var exported = manager.ExportProfile(saved.Id);
            var imported = new Zapret2ProfileManager(file2).ImportProfile(exported);
            var reloaded = new Zapret2ProfileManager(file2).GetCustomProfiles().Single();

            await imported.Id.Should().BeEqualTo(saved.Id);
            await reloaded.Name.Should().BeEqualTo("Lab TLS");
            await reloaded.Positions.Should().BeEqualTo("0,midsld");
            await reloaded.Repeats.Should().BeEqualTo(321);
            await reloaded.FixedPort.Should().BeEqualTo(8443);
            await reloaded.AddressFamily.Should().BeEqualTo("dual");
            await reloaded.InterfaceName.Should().BeEqualTo("Ethernet");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task CustomProfile_RejectsCommandLikeStructuredValues()
    {
        var manager = new Zapret2ProfileManager(Path.Combine(Path.GetTempPath(), $"v2app-p5-{Guid.NewGuid():N}.json"));
        var profile = new Zapret2ProfileDefinition
        {
            Name = "unsafe",
            Payload = "tls_client_hello;calc",
            L7 = "tls",
            Positions = "0,midsld",
            Repeats = 260,
            IpId = "rnd",
            PortMode = "node",
            AddressFamily = "ipv4",
            DestinationScope = "node"
        };

        var validation = manager.Validate(profile);

        await validation.Success.Should().BeFalse();
    }

    [Test]
    public async Task CustomProfileArguments_AreStructuredAndDeterministic()
    {
        var profile = new Zapret2ProfileDefinition
        {
            Payload = "tls_client_hello",
            Positions = "0,1",
            Repeats = 111,
            IpId = "seq"
        };

        var args = Zapret2Manager.BuildStrategyArguments(profile);

        await args.Count.Should().BeEqualTo(2);
        await args[0].Should().BeEqualTo("--payload=tls_client_hello");
        await args[1].Should().BeEqualTo("--lua-desync=tcpseg:pos=0,1:ip_id=seq:repeats=111");
    }

    [Test]
    public async Task RawFilter_CanScopeDualStackAndInterface()
    {
        var filter = Zapret2Manager.BuildRawFilter(
            ["188.114.97.3"],
            ["2001:db8::10"],
            443,
            "node",
            12);

        await filter.Should().BeEqualTo(
            "--wf-raw=(outbound&&tcp.DstPort==443&&(ip.DstAddr==188.114.97.3||ipv6.DstAddr==2001:db8::10)&&ifIdx==12)||(inbound&&tcp.SrcPort==443&&(ip.SrcAddr==188.114.97.3||ipv6.SrcAddr==2001:db8::10)&&ifIdx==12)");
    }

    [Test]
    public async Task PreferredProfile_SaveGetClear_ReturnsToDirect()
    {
        var nodeId = $"p5-preference-{Guid.NewGuid():N}";

        try
        {
            BypassProfileManager.Instance.SetPreferredProfileId(
                nodeId,
                BypassProfileManager.ZapretTlsGenericProfileId);

            await BypassProfileManager.Instance.GetPreferredProfileId(nodeId)
                .Should().BeEqualTo(BypassProfileManager.ZapretTlsGenericProfileId);

            BypassProfileManager.Instance.ClearPreferredProfileId(nodeId);

            await BypassProfileManager.Instance.GetPreferredProfileId(nodeId)
                .Should().BeEqualTo(BypassProfileManager.DirectProfileId);
        }
        finally
        {
            BypassProfileManager.Instance.ClearPreferredProfileId(nodeId);
        }
    }
    [Test]
    public async Task CustomProfile_V2OrderedChain_RoundTripsAndBuildsExactArguments()
    {
        var root = Path.Combine(Path.GetTempPath(), $"v2app-chain-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var manager = new Zapret2ProfileManager(Path.Combine(root, "profiles.json"));
            var saved = manager.SaveCustomProfile(new Zapret2ProfileDefinition
            {
                Name = "chain",
                Payload = "tls_client_hello",
                L7 = "tls",
                LuaDesync =
                [
                    "fake:blob=fake_default_tls:tcp_md5:tcp_seq=-10000",
                    "multidisorder:pos=1,midsld"
                ]
            });

            var args = Zapret2Manager.BuildStrategyArguments(saved);
            var exported = manager.ExportProfile(saved.Id);
            var wrapper = JsonSerializer.Deserialize<Zapret2ProfileExport>(exported)!;

            await wrapper.Schema.Should().BeEqualTo("v2app.zapret2-profile/v2");
            await args.Count.Should().BeEqualTo(3);
            await args[1].Should().BeEqualTo("--lua-desync=fake:blob=fake_default_tls:tcp_md5:tcp_seq=-10000");
            await args[2].Should().BeEqualTo("--lua-desync=multidisorder:pos=1,midsld");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task CustomProfile_RejectsArbitraryLuaOrUnvettedFakeBlob()
    {
        var manager = new Zapret2ProfileManager(Path.Combine(Path.GetTempPath(), $"v2app-chain-{Guid.NewGuid():N}.json"));
        var arbitrary = manager.Validate(new Zapret2ProfileDefinition
        {
            Name = "unsafe",
            LuaDesync = ["os.execute:calc"]
        });
        var unsafeBlob = manager.Validate(new Zapret2ProfileDefinition
        {
            Name = "unsafe-blob",
            LuaDesync = ["fake:blob=@C:/evil.bin:repeats=1"]
        });

        await arbitrary.Success.Should().BeFalse();
        await unsafeBlob.Success.Should().BeFalse();
    }

    [Test]
    public async Task V1Import_RemainsCompatibleAndUsesLegacyTcpsegFields()
    {
        var root = Path.Combine(Path.GetTempPath(), $"v2app-v1-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var manager = new Zapret2ProfileManager(Path.Combine(root, "profiles.json"));
            var json = """{"schema":"v2app.zapret2-profile/v1","profile":{"name":"old","payload":"tls_client_hello","l7":"tls","positions":"0,midsld","repeats":260,"ipId":"rnd","portMode":"node","addressFamily":"ipv4","destinationScope":"node"}}""";
            var imported = manager.ImportProfile(json);
            var args = Zapret2Manager.BuildStrategyArguments(imported);

            await imported.LuaDesync.Count.Should().BeEqualTo(0);
            await args[1].Should().BeEqualTo("--lua-desync=tcpseg:pos=0,midsld:ip_id=rnd:repeats=260");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

}
