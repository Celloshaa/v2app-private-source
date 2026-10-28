namespace ServiceLib.Tests.Manager;

public class PrivateDefaultProfileSeederTests
{
    [Test]
    public async Task PreferenceManifest_MapsOnlyCanonicalSeedProfilesToRecordedStrategies()
    {
        const string direct = "vless://11111111-1111-1111-1111-111111111111@203.0.113.10:443?encryption=none&flow=xtls-rprx-vision&security=reality&sni=www.microsoft.com&fp=chrome&pbk=key&sid=abcd&type=tcp&headerType=none#01-direct-ip-reality";
        const string ws = "vless://22222222-2222-2222-2222-222222222222@example.com:443?encryption=none&security=tls&sni=example.com&fp=chrome&type=ws&host=example.com&path=%2Fws#03-cdn-ws-domain";
        const string xhttp = "vless://33333333-3333-3333-3333-333333333333@example.net:443?encryption=none&security=tls&sni=example.net&fp=chrome&type=xhttp&host=example.net&path=%2Fx#04-cdn-xhttp-domain";
        const string unrelated = "vless://44444444-4444-4444-4444-444444444444@other.example:443?encryption=none&security=tls&sni=other.example&fp=chrome&type=ws&host=other.example&path=%2Fws#other";

        var directProfile = FmtHandler.ResolveConfig(direct, out _)!;
        directProfile.IndexId = "direct-node";
        var wsProfile = FmtHandler.ResolveConfig(ws, out _)!;
        wsProfile.IndexId = "ws-node";
        var xhttpProfile = FmtHandler.ResolveConfig(xhttp, out _)!;
        xhttpProfile.IndexId = "xhttp-node";
        var otherProfile = FmtHandler.ResolveConfig(unrelated, out _)!;
        otherProfile.IndexId = "other-node";

        var manifest = new PrivateDefaultPreferenceManifest
        {
            Schema = "v2app.private-default-preferences/v1",
            Entries =
            [
                new("01-direct-ip-reality", BypassProfileManager.DirectProfileId),
                new("03-cdn-ws-domain", BypassProfileManager.ZapretTlsWsProfileId),
                new("04-cdn-xhttp-domain", BypassProfileManager.ZapretTlsGenericProfileId)
            ]
        };

        var assignments = PrivateDefaultProfileSeeder.ResolvePreferenceAssignments(
            [direct, ws, xhttp],
            [directProfile, wsProfile, xhttpProfile, otherProfile],
            manifest);

        await assignments.Count.Should().BeEqualTo(3);
        await assignments.Should().Contain(("direct-node", BypassProfileManager.DirectProfileId));
        await assignments.Should().Contain(("ws-node", BypassProfileManager.ZapretTlsWsProfileId));
        await assignments.Should().Contain(("xhttp-node", BypassProfileManager.ZapretTlsGenericProfileId));
        await assignments.Any(x => x.NodeId == "other-node").Should().BeFalse();
    }

    [Test]
    public async Task PreferenceManifest_RejectsUnknownSchemaAndMalformedJson()
    {
        var wrong = PrivateDefaultProfileSeeder.LoadPreferenceManifest(
            "{\"schema\":\"other/v1\",\"entries\":[]}");
        var malformed = PrivateDefaultProfileSeeder.LoadPreferenceManifest("{not-json");

        await wrong.Should().BeNull();
        await malformed.Should().BeNull();
    }

    [Test]
    public async Task RecordedZapretPreferences_ArePresentInSmartMatrixStrategies()
    {
        var ws = CreateNode("ws", nameof(ETransport.ws));
        var xhttp = CreateNode("xhttp", nameof(ETransport.xhttp));

        var wsStrategies = ConnectionLabManager.BuildPhase1Strategies(ws);
        var xhttpStrategies = ConnectionLabManager.BuildPhase1Strategies(xhttp);

        await wsStrategies.Select(x => x.StrategyId).Should().Contain(BypassProfileManager.ZapretTlsWsProfileId);
        await xhttpStrategies.Select(x => x.StrategyId).Should().Contain(BypassProfileManager.ZapretTlsGenericProfileId);
    }

    [Test]
    public async Task PrivateDefaults_DeduplicatesExistingAndRepeatedSeedLines()
    {
        const string one = "vless://11111111-1111-1111-1111-111111111111@example.com:443?encryption=none&security=tls&sni=example.com&fp=chrome&type=ws&host=example.com&path=%2Fws#one";
        const string two = "vless://22222222-2222-2222-2222-222222222222@example.net:443?encryption=none&security=tls&sni=example.net&fp=chrome&type=xhttp&host=example.net&path=%2Fx#two";

        var existing = FmtHandler.ResolveConfig(one, out _)!;
        var selected = PrivateDefaultProfileSeeder.SelectMissingSeedLines(
            new[] { one, one, two, "# comment", string.Empty },
            new[] { existing });

        await selected.Count.Should().BeEqualTo(1);
        var parsed = FmtHandler.ResolveConfig(selected[0], out _);
        await parsed.Should().NotBeNull();
        await parsed!.Password.Should().BeEqualTo("22222222-2222-2222-2222-222222222222");
    }

    [Test]
    public async Task VersionedMigration_AdvancesOnlyUnmodifiedAppDefault()
    {
        var previous = new PrivateDefaultsMigrationState
        {
            Schema = "v2app.private-defaults-state/v2",
            AppliedDefaults = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["node"] = BypassProfileManager.ZapretTlsWsProfileId
            }
        };

        var unchanged = PrivateDefaultProfileSeeder.ShouldApplyPreferenceMigration(
            "node",
            BypassProfileManager.ZapretTlsWsProfileId,
            true,
            false,
            previous);
        var overridden = PrivateDefaultProfileSeeder.ShouldApplyPreferenceMigration(
            "node",
            BypassProfileManager.DirectProfileId,
            true,
            false,
            previous);

        await unchanged.Should().BeTrue();
        await overridden.Should().BeFalse();
    }

    [Test]
    public async Task LegacyV1Migration_AdoptsExistingChoiceWithoutRewrite()
    {
        var apply = PrivateDefaultProfileSeeder.ShouldApplyPreferenceMigration(
            "node",
            BypassProfileManager.DirectProfileId,
            false,
            true,
            null);

        await apply.Should().BeFalse();
    }

    [Test]
    public async Task SeedDedup_IgnoresRemarkRenameAndDoesNotReimportSameFunctionalNode()
    {
        const string seed = "vless://11111111-1111-1111-1111-111111111111@example.com:443?encryption=none&security=tls&sni=example.com&fp=chrome&type=ws&host=example.com&path=%2Fws#03-cdn-ws-domain";
        var existing = FmtHandler.ResolveConfig(seed, out _)!;
        existing.Remarks = "renamed-by-user";

        var selected = PrivateDefaultProfileSeeder.SelectMissingSeedLines([seed], [existing]);

        await selected.Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task BundleFingerprint_ChangesWhenSeedOrPreferenceContentChanges()
    {
        var one = PrivateDefaultProfileSeeder.ComputeBundleFingerprint("seed-a", "pref-a");
        var two = PrivateDefaultProfileSeeder.ComputeBundleFingerprint("seed-b", "pref-a");
        var three = PrivateDefaultProfileSeeder.ComputeBundleFingerprint("seed-a", "pref-b");

        await two.Should().NotBeEqualTo(one);
        await three.Should().NotBeEqualTo(one);
    }

    private static ProfileItem CreateNode(string id, string network)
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
            StreamSecurity = Global.StreamSecurity,
            Sni = "example.com"
        };
    }
}
