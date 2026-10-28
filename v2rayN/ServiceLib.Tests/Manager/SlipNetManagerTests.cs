namespace ServiceLib.Tests.Manager;

public class SlipNetManagerTests
{
    [Test]
    public async Task OpaqueUri_RoundTripsWithoutDecodeOrRewrite()
    {
        const string plain = "slipnet://opaque-payload?unknown=a%2Fb&future=1#keep";
        var plainNode = SlipNetFmt.Resolve(plain, out var plainMessage);

        await (plainNode is not null).Should().BeTrue();
        await plainMessage.Should().BeEqualTo(string.Empty);
        await plainNode!.ConfigType.Should().BeEqualTo(EConfigType.SlipNet);
        await plainNode.Address.Should().BeEqualTo(plain);
        await SlipNetFmt.ToUri(plainNode).Should().BeEqualTo(plain);

        const string encrypted = "slipnet-enc://AAECAwQFBgcICQoLDA0ODw==";
        var encryptedNode = SlipNetFmt.Resolve(encrypted, out var encryptedMessage);

        await (encryptedNode is not null).Should().BeTrue();
        await encryptedMessage.Should().BeEqualTo(string.Empty);
        await encryptedNode!.Address.Should().BeEqualTo(encrypted);
        await SlipNetFmt.ToUri(encryptedNode).Should().BeEqualTo(encrypted);
    }

    [Test]
    public async Task PlainOfficialProfile_UsesEmbeddedNameAndPreservesCanonicalUriExactly()
    {
        var fields = Enumerable.Repeat(string.Empty, 62).ToArray();
        fields[0] = "24";
        fields[1] = "vaydns";
        fields[2] = "VayDNS Synthetic Profile";
        fields[3] = "example.invalid";
        var canonical = Global.SlipNetProtocolShare
            + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(string.Join('|', fields)));

        var node = SlipNetFmt.Resolve(canonical, out var message);

        await (node is not null).Should().BeTrue();
        await message.Should().BeEqualTo(string.Empty);
        await node!.Remarks.Should().BeEqualTo("VayDNS Synthetic Profile");
        await node.Address.Should().BeEqualTo(canonical);
        await SlipNetFmt.ToUri(node).Should().BeEqualTo(canonical);
        await SlipNetFmt.GetDisplayName(canonical, "SlipNet").Should().BeEqualTo("VayDNS Synthetic Profile");
    }

    [Test]
    public async Task SlipNetDisplayName_PreservesExplicitUserOverrideAndFallsBackSafely()
    {
        var fields = Enumerable.Repeat(string.Empty, 11).ToArray();
        fields[0] = "1";
        fields[1] = "ss";
        fields[2] = "Embedded Name";
        var canonical = Global.SlipNetProtocolShare
            + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(string.Join('|', fields)));

        await SlipNetFmt.GetDisplayName(canonical, "My Manual Name").Should().BeEqualTo("My Manual Name");
        await SlipNetFmt.GetDisplayName(canonical, "SlipNet").Should().BeEqualTo("Embedded Name");
        await SlipNetFmt.GetDisplayName("slipnet://not-base64", "SlipNet").Should().BeEqualTo("SlipNet");
        await SlipNetFmt.GetDisplayName("slipnet-enc://AAECAwQFBg==", null).Should().BeEqualTo("SlipNet");
    }

    [Test]
    public async Task SlipNetDisplayName_FollowsOfficialForwardCompatibleHeader()
    {
        var fields = Enumerable.Repeat(string.Empty, 80).ToArray();
        fields[0] = "99";
        fields[1] = "vaydns";
        fields[2] = "Future Name";
        var canonical = Global.SlipNetProtocolShare
            + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(string.Join('|', fields)));

        var node = SlipNetFmt.Resolve(canonical, out _);

        await node!.Remarks.Should().BeEqualTo("Future Name");
        await SlipNetFmt.ToUri(node).Should().BeEqualTo(canonical);
    }

    [Test]
    public async Task SlipNetDisplayName_RejectsMalformedMetadataWithoutChangingOpaqueConfig()
    {
        var payloads = new[]
        {
            "0|ss|Unsupported" + new string('|', 8),
            "invalid|ss|Unsupported" + new string('|', 8),
            "24|vaydns|Truncated",
            "24|vaydns|  " + new string('|', 8),
            "24|vaydns|Injected\nName" + new string('|', 8),
            "24|vaydns|Name\0" + new string('|', 8)
        };
        foreach (var payload in payloads)
        {
            var canonical = Global.SlipNetProtocolShare
                + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(payload));
            var node = SlipNetFmt.Resolve(canonical, out _);
            await node!.Remarks.Should().BeEqualTo("SlipNet");
            await SlipNetFmt.ToUri(node).Should().BeEqualTo(canonical);
        }

        var invalidUtf8 = Global.SlipNetProtocolShare + Convert.ToBase64String([0xff, 0xfe, 0xfd]);
        await SlipNetFmt.GetDisplayName(invalidUtf8).Should().BeEqualTo("SlipNet");
    }

    [Test]
    public async Task SlipNetDisplayName_PreservesUnicodeNameInRowsAndBridgeWithoutLeakingUri()
    {
        const string name = "مسیر آزمایشی 🌐";
        var fields = Enumerable.Repeat(string.Empty, 62).ToArray();
        fields[0] = "24";
        fields[1] = "vaydns";
        fields[2] = name;
        var canonical = Global.SlipNetProtocolShare
            + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(string.Join('|', fields)));
        var source = new ProfileItem
        {
            ConfigType = EConfigType.SlipNet,
            Remarks = "SlipNet",
            Address = canonical
        };

        var bridge = SlipNetManager.CreateBridgeProfile(source, 39110);

        await SlipNetFmt.GetDisplayName(canonical, source.Remarks).Should().BeEqualTo(name);
        await source.GetDisplayName().Should().BeEqualTo(name);
        await source.GetSummary().Should().BeEqualTo($"[SlipNet] {name}");
        await source.GetSummary().Contains(canonical, StringComparison.Ordinal).Should().BeFalse();
        var model = new ProfileItemModel
        {
            ConfigType = EConfigType.SlipNet,
            Remarks = "SlipNet",
            Address = canonical,
            Port = 0
        };
        await model.GetDisplayName().Should().BeEqualTo(name);
        await model.GetSummary().Should().BeEqualTo($"[SlipNet] {name}");
        await model.GetSummary().Contains(canonical, StringComparison.Ordinal).Should().BeFalse();
        await bridge.Remarks.Should().BeEqualTo(name);
        await bridge.Address.Should().BeEqualTo(Global.Loopback);
        await SlipNetFmt.ToUri(source).Should().BeEqualTo(canonical);
    }

    [Test]
    public async Task SlipNetEditorNamePolicy_TracksAutomaticNameButPreservesManualRename()
    {
        await ServiceLib.ViewModels.SlipNetViewModel.ResolveRemarksAfterUriChange(
            "SlipNet",
            "First config",
            "Second config").Should().BeEqualTo("Second config");

        await ServiceLib.ViewModels.SlipNetViewModel.ResolveRemarksAfterUriChange(
            "First config",
            "First config",
            "Second config").Should().BeEqualTo("Second config");

        await ServiceLib.ViewModels.SlipNetViewModel.ResolveRemarksAfterUriChange(
            "Personal label",
            "Second config",
            "Third config").Should().BeEqualTo("Personal label");
    }

    [Test]
    public async Task BridgeProfile_UsesOnlyLocalSocksAndDoesNotExposeCanonicalUri()
    {
        const string canonical = "slipnet://opaque-secret-payload";
        var source = new ProfileItem
        {
            IndexId = "slipnet-node",
            ConfigType = EConfigType.SlipNet,
            CoreType = ECoreType.Xray,
            Remarks = "SlipNet",
            Address = canonical,
            Port = 0
        };

        var bridge = SlipNetManager.CreateBridgeProfile(source, 39110);

        await bridge.ConfigType.Should().BeEqualTo(EConfigType.SOCKS);
        await bridge.CoreType.Should().BeEqualTo(ECoreType.Xray);
        await bridge.Address.Should().BeEqualTo(Global.Loopback);
        await bridge.Port.Should().BeEqualTo(39110);
        await bridge.Address.Contains("slipnet", StringComparison.OrdinalIgnoreCase).Should().BeFalse();
        await bridge.GetSummary().Contains(canonical, StringComparison.Ordinal).Should().BeFalse();
    }

    [Test]
    public async Task SocksReadiness_RequiresRealSocks5Greeting()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var server = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            var stream = client.GetStream();
            var greeting = new byte[3];
            var read = await stream.ReadAsync(greeting);
            if (read == 3 && greeting.SequenceEqual(new byte[] { 0x05, 0x01, 0x00 }))
            {
                await stream.WriteAsync(new byte[] { 0x05, 0x00 });
            }
        });

        try
        {
            var ready = await SlipNetManager.WaitForSocksReadyAsync(
                port,
                TimeSpan.FromSeconds(2),
                () => true);

            await ready.Should().BeTrue();
            await server;
        }
        finally
        {
            listener.Stop();
        }
    }

    [Test]
    public async Task SocksReadiness_AllowsBoundedHandshakeLatency()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var server = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            var stream = client.GetStream();
            var greeting = new byte[3];
            var read = await stream.ReadAsync(greeting);
            if (read == 3 && greeting.SequenceEqual(new byte[] { 0x05, 0x01, 0x00 }))
            {
                await Task.Delay(250);
                await stream.WriteAsync(new byte[] { 0x05, 0x00 });
            }
        });

        try
        {
            var ready = await SlipNetManager.WaitForSocksReadyAsync(
                port,
                TimeSpan.FromSeconds(2),
                () => true);

            await ready.Should().BeTrue();
            await server;
        }
        finally
        {
            listener.Stop();
        }
    }

    [Test]
    public async Task SocksReadiness_TimeoutReturnsFalseInsteadOfThrowing()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        var ready = await SlipNetManager.WaitForSocksReadyAsync(
            port,
            TimeSpan.FromMilliseconds(180),
            () => true);

        await ready.Should().BeFalse();
    }

    [Test]
    public async Task Sanitizer_RedactsCanonicalUriCredentialsAndPrivateMaterial()
    {
        const string canonical = "slipnet://user:pass@example.invalid/path?token=very-secret";
        var raw = $"connect {canonical} password=hunter2 private_key=abc123 https://demo:secret@example.invalid";
        var safe = SlipNetManager.SanitizeOutput(raw, canonical);

        await safe.Contains(canonical, StringComparison.Ordinal).Should().BeFalse();
        await safe.Contains("hunter2", StringComparison.Ordinal).Should().BeFalse();
        await safe.Contains("abc123", StringComparison.Ordinal).Should().BeFalse();
        await safe.Contains("demo:secret", StringComparison.Ordinal).Should().BeFalse();
        await safe.Should().Contain("[slipnet-config-redacted]");
    }
    [Test]
    public async Task ConnectArguments_CoverEveryPinnedV255ConnectOverride()
    {
        const string uri = "slipnet://opaque-secret";
        var node = new ProfileItem
        {
            ConfigType = EConfigType.SlipNet,
            Address = uri
        };
        node.SetProtocolExtra(new ProtocolExtraItem
        {
            SlipNetDns = "1.1.1.1:53",
            SlipNetDirect = true,
            SlipNetHost = "0.0.0.0",
            SlipNetPort = 9050,
            SlipNetUtls = "Chrome_120",
            SlipNetMaxQuerySize = 80,
            SlipNetMaxQnameLen = 120,
            SlipNetResolverMode = "fast",
            SlipNetSpreadCount = 2,
            SlipNetVayRecordType = "cname",
            SlipNetVayRps = 0,
            SlipNetVayDnsttCompat = true,
            SlipNetVayIdleTimeout = 11,
            SlipNetVayKeepalive = 3,
            SlipNetVayUdpTimeout = 650,
            SlipNetVayMaxLabels = 0,
            SlipNetVayClientIdSize = 4
        });

        var args = SlipNetManager.BuildConnectArguments(node, "0.0.0.0", 9050);
        var joined = string.Join(" ", args);

        await joined.Should().Contain("--host 0.0.0.0 --port 9050");
        await joined.Should().Contain("--dns 1.1.1.1:53");
        await joined.Should().Contain("--direct");
        await joined.Should().Contain("--utls Chrome_120");
        await joined.Should().Contain("--max-query-size 80");
        await joined.Should().Contain("--max-qname-len 120");
        await joined.Should().Contain("--resolver-mode fast");
        await joined.Should().Contain("--spread-count 2");
        await joined.Should().Contain("--vaydns-record-type cname");
        await joined.Should().Contain("--vaydns-rps 0");
        await joined.Should().Contain("--vaydns-dnstt-compat");
        await joined.Should().Contain("--vaydns-idle-timeout 11");
        await joined.Should().Contain("--vaydns-keepalive 3");
        await joined.Should().Contain("--vaydns-udp-timeout 650");
        await joined.Should().Contain("--vaydns-max-labels 0");
        await joined.Should().Contain("--vaydns-client-id-size 4");
        await args.Last().Should().BeEqualTo(uri);
    }

    [Test]
    public async Task SimpleScan_UsesConfigBundledResolversAndHostOwnedOutputOnly()
    {
        var node = new ProfileItem
        {
            ConfigType = EConfigType.SlipNet,
            Address = "slipnet://opaque-secret"
        };
        var args = SlipNetManager.BuildScanArguments(
            node,
            new SlipNetScanOptions(),
            @"C:\app\bin\slipnet\resolvers.txt",
            @"C:\temp\results.txt");

        await args.Count.Should().BeEqualTo(7);
        await string.Join("|", args).Should().BeEqualTo(
            @"scan|--config|slipnet://opaque-secret|--ips|C:\app\bin\slipnet\resolvers.txt|--output|C:\temp\results.txt");
    }

    [Test]
    public async Task AdvancedScanArguments_CoverEveryPinnedV255ScannerFlag()
    {
        var node = new ProfileItem
        {
            ConfigType = EConfigType.SlipNet,
            Address = "slipnet://opaque-secret"
        };
        var options = new SlipNetScanOptions
        {
            UseConfig = false,
            Domain = "t.example.com",
            ResolverIp = "8.8.8.8",
            TimeoutMs = 1234,
            Concurrency = 42,
            DnsPort = 5353,
            E2E = true,
            PublicKey = "PUBKEY",
            NoizDns = true,
            E2EConcurrency = 7,
            E2ETimeoutMs = 9000,
            E2EUrl = "https://example.com/204",
            E2EThreshold = 0,
            Verify = true,
            PrismTimeoutMs = 2345,
            Probes = 4,
            Threshold = 3,
            ResponseSize = 0,
            Prefilter = true,
            MaxQuerySize = 70
        };

        var args = SlipNetManager.BuildScanArguments(node, options, null, "results.txt");
        var joined = string.Join(" ", args);

        await joined.Should().Contain("scan --domain t.example.com --ip 8.8.8.8");
        await joined.Should().Contain("--timeout 1234");
        await joined.Should().Contain("--concurrency 42");
        await joined.Should().Contain("--port 5353");
        await joined.Should().Contain("--e2e");
        await joined.Should().Contain("--pubkey PUBKEY");
        await joined.Should().Contain("--noizdns");
        await joined.Should().Contain("--e2e-concurrency 7");
        await joined.Should().Contain("--e2e-timeout 9000");
        await joined.Should().Contain("--e2e-url https://example.com/204");
        await joined.Should().Contain("--e2e-threshold 0");
        await joined.Should().Contain("--verify");
        await joined.Should().Contain("--prism-timeout 2345");
        await joined.Should().Contain("--probes 4");
        await joined.Should().Contain("--threshold 3");
        await joined.Should().Contain("--response-size 0");
        await joined.Should().Contain("--prefilter");
        await joined.Should().Contain("--max-query-size 70");
        await joined.Should().Contain("--output results.txt");

        var remaining = SlipNetManager.BuildScanArguments(node, options with
        {
            E2E = false,
            E2EOnly = true,
            NoizDns = false,
            VayDns = true
        }, null, "results.txt");
        var remainingJoined = string.Join(" ", remaining);
        await remainingJoined.Should().Contain("--e2e-only");
        await remainingJoined.Should().Contain("--vaydns");
    }

    [Test]
    public async Task CommandPreviews_MaskOpaqueUriAndExposeHostOwnedDefaults()
    {
        const string uri = "slipnet-enc://opaque-secret";
        var node = new ProfileItem
        {
            ConfigType = EConfigType.SlipNet,
            Address = uri
        };

        var connect = SlipNetManager.BuildConnectCommandPreview(node);
        var scan = SlipNetManager.BuildScanCommandPreview(node, new SlipNetScanOptions());

        await connect.Contains(uri, StringComparison.Ordinal).Should().BeFalse();
        await connect.Should().Contain("[slipnet-config-redacted]");
        await connect.Should().Contain("--host 127.0.0.1");
        await connect.Should().Contain("--port <auto-free-port>");
        await scan.Contains(uri, StringComparison.Ordinal).Should().BeFalse();
        await scan.Should().Contain("--ips <bundled-resolvers.txt>");
        await scan.Should().Contain("--output <temporary-results-file>");
    }

    [Test]
    public async Task BridgeCoordinates_FollowCustomListenHostSafely()
    {
        await SlipNetManager.ResolveBridgeHost("0.0.0.0").Should().BeEqualTo(Global.Loopback);
        await SlipNetManager.ResolveBridgeHost("localhost").Should().BeEqualTo(Global.Loopback);
        await SlipNetManager.ResolveBridgeHost("192.0.2.10").Should().BeEqualTo("192.0.2.10");

        var source = new ProfileItem
        {
            IndexId = "slipnet-node",
            ConfigType = EConfigType.SlipNet,
            Address = "slipnet://opaque"
        };
        var bridge = SlipNetManager.CreateBridgeProfile(source, "192.0.2.10", 9050);
        await bridge.Address.Should().BeEqualTo("192.0.2.10");
        await bridge.Port.Should().BeEqualTo(9050);
    }

}
