namespace ServiceLib.Tests.Manager;

public class PrivateDefaultRuntimePolicyManagerTests
{
    [Test]
    public async Task FunctionalIdentity_IgnoresEditableRemark()
    {
        const string seed = "vless://22222222-2222-2222-2222-222222222222@example.com:443?encryption=none&security=tls&sni=example.com&fp=chrome&type=ws&host=example.com&path=%2Fws#03-cdn-ws-domain";
        var node = FmtHandler.ResolveConfig(seed, out _)!;
        var before = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(node);

        node.Remarks = "user renamed this profile";
        var after = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(node);

        await after.Should().BeEqualTo(before);
    }

    [Test]
    public async Task SeedPolicyMap_KeepsMeasuredEarlyDataAfterRuntimeRename()
    {
        const string seed03 = "vless://22222222-2222-2222-2222-222222222222@example.com:443?encryption=none&security=tls&sni=example.com&fp=chrome&type=ws&host=example.com&path=%2Fws#03-cdn-ws-domain";
        const string seed10 = "vless://33333333-3333-3333-3333-333333333333@example.net:443?encryption=none&security=tls&sni=example.net&fp=chrome&type=ws&host=example.net&path=%2Fa#10-true-fronting-ws";
        const string seed11 = "vless://44444444-4444-4444-4444-444444444444@example.org:443?encryption=none&security=tls&sni=example.org&fp=chrome&type=ws&host=example.org&path=%2Fb#11-cdn-ws-v6-origin";
        var policies = PrivateDefaultRuntimePolicyManager.BuildWsEarlyDataPolicies([seed03, seed10, seed11]);

        var node03 = FmtHandler.ResolveConfig(seed03, out _)!;
        node03.Remarks = "renamed";
        var id03 = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(node03)!;
        var id10 = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(FmtHandler.ResolveConfig(seed10, out _)!)!;
        var id11 = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(FmtHandler.ResolveConfig(seed11, out _)!)!;

        await policies[id03].Should().BeEqualTo(2048);
        await policies[id10].Should().BeEqualTo(2048);
        await policies[id11].Should().BeEqualTo(2560);
    }

    [Test]
    public async Task FunctionalIdentity_ChangesWhenRealTransportConfigurationChanges()
    {
        const string seed = "vless://22222222-2222-2222-2222-222222222222@example.com:443?encryption=none&security=tls&sni=example.com&fp=chrome&type=ws&host=example.com&path=%2Fws#03-cdn-ws-domain";
        var node = FmtHandler.ResolveConfig(seed, out _)!;
        var before = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(node);

        node.SetTransportExtra(node.GetTransportExtra() with { Path = "/different" });
        var after = PrivateDefaultRuntimePolicyManager.GetFunctionalIdentity(node);

        await after.Should().NotBeEqualTo(before);
    }
}
