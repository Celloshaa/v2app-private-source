namespace ServiceLib.Tests.CoreConfig;

public class CoreConfigHandlerIsolatedSmartTestTests
{
    [Test]
    [Arguments(ECoreType.Xray, "port")]
    [Arguments(ECoreType.sing_box, "listen_port")]
    public async Task ExactPortSpeedtestConfig_UsesSingleInboundAndDoesNotInheritUserExtraPorts(
        ECoreType coreType,
        string portProperty)
    {
        var config = CoreConfigTestFactory.CreateConfig(coreType);
        var inbound = config.Inbound.Single();
        inbound.LocalPort = 10808;
        inbound.SecondLocalPortEnabled = true;
        inbound.AllowLANConn = true;
        inbound.NewPort4LAN = true;
        config.TunModeItem.EnableTun = false;
        CoreConfigTestFactory.BindAppManagerConfig(config);

        var node = CoreConfigTestFactory.CreateVmessNode(coreType, "isolated-smart", "isolated-smart");
        var context = CoreConfigTestFactory.CreateContext(config, node, coreType);
        var path = Path.Combine(Path.GetTempPath(), $"v2app-smart-{Guid.NewGuid():N}.json");
        const int requestedPort = 24091;

        try
        {
            var result = await CoreConfigHandler.GenerateClientSpeedtestConfig(context, requestedPort, path);

            await result.Success.Should().BeTrue();
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var inbounds = document.RootElement.GetProperty("inbounds");
            await inbounds.GetArrayLength().Should().BeEqualTo(1);
            await inbounds[0].GetProperty(portProperty).GetInt32().Should().BeEqualTo(requestedPort);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
    [Test]
    public async Task XrayExactPortSpeedtestConfig_PreservesSniffingAndRouteOnlyVariant()
    {
        var config = CoreConfigTestFactory.CreateConfig(ECoreType.Xray);
        var inbound = config.Inbound.Single();
        inbound.SniffingEnabled = true;
        inbound.DestOverride = ["http", "tls"];
        inbound.RouteOnly = true;
        config.TunModeItem.EnableTun = false;
        CoreConfigTestFactory.BindAppManagerConfig(config);

        var node = CoreConfigTestFactory.CreateVmessNode(ECoreType.Xray, "route-only-smart", "route-only-smart");
        var context = CoreConfigTestFactory.CreateContext(config, node, ECoreType.Xray);
        var path = Path.Combine(Path.GetTempPath(), $"v2app-smart-route-{Guid.NewGuid():N}.json");

        try
        {
            var result = await CoreConfigHandler.GenerateClientSpeedtestConfig(context, 24092, path);

            await result.Success.Should().BeTrue();
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var sniffing = document.RootElement.GetProperty("inbounds")[0].GetProperty("sniffing");
            await sniffing.GetProperty("enabled").GetBoolean().Should().BeTrue();
            await sniffing.GetProperty("routeOnly").GetBoolean().Should().BeTrue();
            var overrides = sniffing.GetProperty("destOverride").EnumerateArray().Select(x => x.GetString()).ToList();
            await overrides.Should().Contain("http");
            await overrides.Should().Contain("tls");
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Test]
    public async Task XrayExactPortSpeedtestConfig_PreservesProxyDialHappyEyeballs()
    {
        var config = CoreConfigTestFactory.CreateConfig(ECoreType.Xray);
        config.SimpleDNSItem.Strategy4ProxyDial = "UseIP";
        config.SimpleDNSItem.EnableHappyEyeballs = true;
        config.SimpleDNSItem.AddCommonHosts = true;
        config.SimpleDNSItem.DirectDNS = "119.29.29.29";
        config.SimpleDNSItem.RemoteDNS = "https://cloudflare-dns.com/dns-query";
        config.HappyEyeballs4RayItem = new HappyEyeballs4RayItem
        {
            TryDelayMs = 250,
            PrioritizeIPv6 = true,
            Interleave = 1,
            MaxConcurrentTry = 4,
        };
        CoreConfigTestFactory.BindAppManagerConfig(config);

        var node = CoreConfigTestFactory.CreateVmessNode(ECoreType.Xray, "happy-smart", "happy-smart");
        var context = CoreConfigTestFactory.CreateContext(config, node, ECoreType.Xray);
        var path = Path.Combine(Path.GetTempPath(), $"v2app-smart-happy-{Guid.NewGuid():N}.json");

        try
        {
            var result = await CoreConfigHandler.GenerateClientSpeedtestConfig(context, 24093, path);

            await result.Success.Should().BeTrue();
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var proxy = document.RootElement.GetProperty("outbounds").EnumerateArray()
                .First(x => x.GetProperty("tag").GetString() == Global.ProxyTag);
            var sockopt = proxy.GetProperty("streamSettings").GetProperty("sockopt");
            await sockopt.GetProperty("domainStrategy").GetString().Should().BeEqualTo("UseIP");
            var happy = sockopt.GetProperty("happyEyeballs");
            await happy.GetProperty("tryDelayMs").GetInt32().Should().BeEqualTo(250);
            await happy.GetProperty("prioritizeIPv6").GetBoolean().Should().BeTrue();
            await happy.GetProperty("interleave").GetInt32().Should().BeEqualTo(1);
            await happy.GetProperty("maxConcurrentTry").GetInt32().Should().BeEqualTo(4);
            await document.RootElement.TryGetProperty("dns", out _).Should().BeFalse();
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

}
