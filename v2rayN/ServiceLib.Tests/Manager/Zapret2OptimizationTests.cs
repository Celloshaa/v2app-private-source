namespace ServiceLib.Tests.Manager;

public class Zapret2OptimizationTests
{
    [Test]
    public async Task Catalog_CoversSourceDerivedTlsFamiliesWithoutDuplicateIds()
    {
        var strategies = Zapret2OptimizationCatalog.BuildTlsForceSpace();

        await strategies.Count.Should().BeEqualTo(73);
        await strategies.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count().Should().BeEqualTo(strategies.Count);
        await strategies.Select(x => x.Family).Should().Contain("tcpseg");
        await strategies.Select(x => x.Family).Should().Contain("multisplit");
        await strategies.Select(x => x.Family).Should().Contain("multidisorder");
        await strategies.Select(x => x.Family).Should().Contain("seqovl");
        await strategies.Select(x => x.Family).Should().Contain("fake");
        await strategies.Select(x => x.Family).Should().Contain("fake-fooling");
        await strategies.Select(x => x.Family).Should().Contain("fake+multidisorder");
        await strategies.Any(x => x.LuaDesync.Contains("tcpseg:pos=0,midsld:ip_id=rnd:repeats=260")).Should().BeTrue();
        await strategies.Any(x => x.LuaDesync.Contains("multisplit:pos=sniext+4")).Should().BeTrue();
        await strategies.Any(x => x.LuaDesync.Contains("multidisorder:pos=midsld")).Should().BeTrue();
        await strategies.Any(x => x.LuaDesync.Contains("tcpseg:pos=0,-1:seqovl=1") && x.LuaDesync.Contains("drop")).Should().BeTrue();
        await strategies.Any(x => x.LuaDesync.Contains("fake:blob=fake_default_tls:tcp_md5:repeats=11")).Should().BeTrue();
    }

    [Test]
    public async Task RawFilter_UsesOwnedSourcePortsSoConcurrentStrategiesDoNotShareCaptureIdentity()
    {
        var first = Zapret2Manager.BuildRawFilter(
            ["203.0.113.10"], [], 443, "node", null, [41001, 41002]);
        var second = Zapret2Manager.BuildRawFilter(
            ["203.0.113.10"], [], 443, "node", null, [42001, 42002]);

        await first.Should().Contain("tcp.SrcPort==41001");
        await first.Should().Contain("tcp.DstPort==41002");
        await first.Should().NotContain("42001");
        await second.Should().Contain("tcp.SrcPort==42001");
        await second.Should().NotContain("41001");
        await first.Should().Contain("ip.DstAddr==203.0.113.10");
        await first.Should().Contain("tcp.DstPort==443");
    }

    [Test]
    public async Task Relay_ReservesExactOutboundSourcePortBeforeForwarding()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var remotePort = ((IPEndPoint)listener.LocalEndpoint).Port;
        var acceptedSourcePort = 0;
        var serverTask = Task.Run(async () =>
        {
            using var remote = await listener.AcceptTcpClientAsync();
            acceptedSourcePort = ((IPEndPoint)remote.Client.RemoteEndPoint!).Port;
            var stream = remote.GetStream();
            var buffer = new byte[4];
            await stream.ReadExactlyAsync(buffer);
            await stream.WriteAsync(buffer);
        });

        await using var relay = Zapret2FlowRelay.Reserve(IPAddress.Loopback, remotePort, 1);
        var ownedPort = relay.SourcePorts.Single();
        relay.Start();

        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, relay.ListenPort);
        var clientStream = client.GetStream();
        await clientStream.WriteAsync("ping"u8.ToArray());
        var echoed = new byte[4];
        await clientStream.ReadExactlyAsync(echoed);
        await serverTask;
        listener.Stop();

        await Encoding.ASCII.GetString(echoed).Should().BeEqualTo("ping");
        await acceptedSourcePort.Should().BeEqualTo(ownedPort);
    }

    [Test]
    public async Task RelayNodeBuilder_PreservesAuthorityWhileRedirectingTransportToLoopback()
    {
        var source = new ProfileItem
        {
            IndexId = "w2-node",
            Remarks = "w2",
            ConfigType = EConfigType.VMess,
            CoreType = ECoreType.Xray,
            Address = "origin.example.com",
            Port = 443,
            Password = Guid.NewGuid().ToString(),
            Network = nameof(ETransport.ws),
            StreamSecurity = Global.StreamSecurity,
            Sni = string.Empty,
            Subid = string.Empty
        };
        source.SetTransportExtra(new TransportExtraItem { Path = "/ws" });

        var relayNode = Zapret2RelayNodeBuilder.Build(source, 23001);

        await relayNode.Address.Should().BeEqualTo(Global.Loopback);
        await relayNode.Port.Should().BeEqualTo(23001);
        await relayNode.Sni.Should().BeEqualTo("origin.example.com");
        await relayNode.GetTransportExtra().Host.Should().BeEqualTo("origin.example.com");
        await source.Address.Should().BeEqualTo("origin.example.com");
        await source.Port.Should().BeEqualTo(443);
        await source.Sni.IsNullOrEmpty().Should().BeTrue();
        await source.GetTransportExtra().Host.IsNullOrEmpty().Should().BeTrue();
    }
}
