namespace ServiceLib.Tests.Manager;

public class DomainCandidateResolverManagerTests
{
    [Test]
    public async Task Targets_ClassifyTlsFrontingAndRealityWithoutInventedBypass()
    {
        var manager = new DomainCandidateResolverManager(
            Path.Combine(Path.GetTempPath(), $"p6-catalog-{Guid.NewGuid():N}.json"),
            Path.Combine(Path.GetTempPath(), $"p6-cache-{Guid.NewGuid():N}.json"));

        var tlsWs = MakeWsNode("tls-node", Global.StreamSecurity, "origin.example", "host.example");
        var tlsTargets = manager.GetTargets(tlsWs);

        await tlsTargets.Any(x => x.Field == DomainCandidateField.Sni).Should().BeTrue();
        await tlsTargets.Any(x => x.Field == DomainCandidateField.Host).Should().BeTrue();

        var realityWs = MakeWsNode("reality-node", Global.StreamSecurityReality, "reality.example", "host.example");
        var realityTargets = manager.GetTargets(realityWs);

        await realityTargets.Any(x => x.Field == DomainCandidateField.Sni).Should().BeFalse();
        await realityTargets.Any(x => x.Field == DomainCandidateField.Host).Should().BeTrue();

        var capabilities = manager.GetCapabilitySummary(realityWs);
        await capabilities.Single(x => x.Name == "Direct REALITY").Status.Should().Contain("node-native");
        await capabilities.Single(x => x.Name == "Explicit MASQUE H2 selector").Status.Should().Contain("Unavailable");
        await capabilities.Single(x => x.Name == "Personal REALITY parent tunnel").Status.Should().BeEqualTo("Not exposed");
    }

    [Test]
    public async Task CanResolve_UsesResolverTargetsAndPreservesRealitySniBoundary()
    {
        var manager = new DomainCandidateResolverManager(
            Path.Combine(Path.GetTempPath(), $"p6-catalog-{Guid.NewGuid():N}.json"),
            Path.Combine(Path.GetTempPath(), $"p6-cache-{Guid.NewGuid():N}.json"));

        var tlsIp = MakeWsNode("tls-ip", Global.StreamSecurity, "origin.example", "front.example");
        tlsIp.Address = "95.182.89.248";
        var realityWsIp = MakeWsNode("reality-ws-ip", Global.StreamSecurityReality, "reality.example", "front.example");
        realityWsIp.Address = "95.182.89.248";
        var realityRawIp = MakeWsNode("reality-raw-ip", Global.StreamSecurityReality, "reality.example", "front.example");
        realityRawIp.Address = "95.182.89.248";
        realityRawIp.Network = nameof(ETransport.raw);
        realityRawIp.SetTransportExtra(new TransportExtraItem());

        await manager.CanResolve(tlsIp).Should().BeTrue();
        await manager.CanResolve(realityWsIp).Should().BeTrue();
        await manager.CanResolve(realityRawIp).Should().BeFalse();
    }

    [Test]
    public async Task CandidatePlan_IsExhaustiveAndManualUsesSamePipeline()
    {
        var root = Path.Combine(Path.GetTempPath(), $"p6-plan-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var catalogPath = Path.Combine(root, "domain-candidates.json");
        var cachePath = Path.Combine(root, "cache.json");

        try
        {
            var catalog = new DomainCandidateCatalog
            {
                Candidates = Enumerable.Range(1, 20)
                    .Select(i => new DomainCandidateCatalogEntry
                    {
                        Domain = $"candidate-{i}.example.com",
                        Tags = ["front-candidate", "tls"],
                        Priority = i,
                        Source = "test-catalog"
                    })
                    .ToList()
            };
            File.WriteAllText(catalogPath, JsonSerializer.Serialize(catalog));

            var manager = new DomainCandidateResolverManager(catalogPath, cachePath);
            var node = MakeWsNode("node", Global.StreamSecurity, "sni.example.com", "current.example.com");
            var target = manager.GetTargets(node).Single(x => x.Field == DomainCandidateField.Host);

            var plan = manager.BuildCandidatePlan(node, target, "manual.example.com");

            await plan.Count.Should().BeEqualTo(22);
            await plan.Any(x => x.Candidate == "candidate-20.example.com").Should().BeTrue();
            await plan.Any(x => x.Candidate == "current.example.com" && x.Source == "current value").Should().BeTrue();
            await plan.Any(x => x.Candidate == "manual.example.com" && x.Source == "manual").Should().BeTrue();
            await plan.Select(x => x.Candidate).Distinct(StringComparer.OrdinalIgnoreCase).Count().Should().BeEqualTo(plan.Count);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task CandidateCopy_ChangesOnlySelectedFieldAndLeavesOriginalImmutable()
    {
        var manager = new DomainCandidateResolverManager(
            Path.Combine(Path.GetTempPath(), $"p6-catalog-{Guid.NewGuid():N}.json"),
            Path.Combine(Path.GetTempPath(), $"p6-cache-{Guid.NewGuid():N}.json"));

        var node = MakeWsNode("copy-node", Global.StreamSecurity, "sni.example.com", "old.example.com");
        node.Password = "credential-marker";
        node.PublicKey = "public-key-marker";
        var originalJson = JsonUtils.Serialize(node, false);

        var copy = manager.CreateCandidateCopy(node, DomainCandidateField.Host, "new.example.com");

        await node.GetTransportExtra().Host.Should().BeEqualTo("old.example.com");
        await copy.GetTransportExtra().Host.Should().BeEqualTo("new.example.com");
        await copy.Sni.Should().BeEqualTo(node.Sni);
        await copy.Address.Should().BeEqualTo(node.Address);
        await copy.Port.Should().BeEqualTo(node.Port);
        await copy.Password.Should().BeEqualTo(node.Password);
        await copy.PublicKey.Should().BeEqualTo(node.PublicKey);
        await JsonUtils.Serialize(node, false).Should().BeEqualTo(originalJson);
    }

    [Test]
    public async Task CachedPass_IsPrioritizedAheadOfCurrentAndCatalog()
    {
        var root = Path.Combine(Path.GetTempPath(), $"p6-cache-order-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var catalogPath = Path.Combine(root, "domain-candidates.json");
        var cachePath = Path.Combine(root, "cache.json");

        try
        {
            File.WriteAllText(catalogPath, JsonSerializer.Serialize(new DomainCandidateCatalog
            {
                Candidates =
                [
                    new()
                    {
                        Domain = "catalog.example.com",
                        Tags = ["front-candidate", "tls"],
                        Priority = 1,
                        Source = "test-catalog"
                    }
                ]
            }));

            var node = MakeWsNode("cached-node", Global.StreamSecurity, "sni.example.com", "current.example.com");
            var bootstrap = new DomainCandidateResolverManager(catalogPath, cachePath);
            var target = bootstrap.GetTargets(node).Single(x => x.Field == DomainCandidateField.Host);

            File.WriteAllText(cachePath, JsonSerializer.Serialize(new List<DomainCandidateCacheEntry>
            {
                new()
                {
                    NodeId = node.IndexId,
                    TransportClass = target.TransportClass,
                    Field = target.Field,
                    Candidate = "winner.example.com",
                    LastResult = DomainCandidateStatus.Pass,
                    LastVerifiedUtc = DateTime.UtcNow,
                    SuccessCount = 2
                }
            }));

            var manager = new DomainCandidateResolverManager(catalogPath, cachePath);
            var plan = manager.BuildCandidatePlan(node, target, "manual.example.com");

            await plan[0].Candidate.Should().BeEqualTo("winner.example.com");
            await plan[0].Source.Should().BeEqualTo("last PASS");
            await plan.Any(x => x.Candidate == "current.example.com").Should().BeTrue();
            await plan.Any(x => x.Candidate == "manual.example.com").Should().BeTrue();
            await plan.Any(x => x.Candidate == "catalog.example.com").Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task ApplyCandidate_RejectsUnverifiedResultBeforePersistence()
    {
        var manager = new DomainCandidateResolverManager(
            Path.Combine(Path.GetTempPath(), $"p6-catalog-{Guid.NewGuid():N}.json"),
            Path.Combine(Path.GetTempPath(), $"p6-cache-{Guid.NewGuid():N}.json"));
        var node = MakeWsNode("apply-node", Global.StreamSecurity, "sni.example.com", "host.example.com");
        var target = manager.GetTargets(node).Single(x => x.Field == DomainCandidateField.Host);
        var rejected = false;

        try
        {
            await manager.ApplyCandidateAsync(
                node,
                target,
                new DomainCandidateResult
                {
                    Candidate = "unverified.example.com",
                    Status = DomainCandidateStatus.Fail,
                    FullVerified = true
                });
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }

        await rejected.Should().BeTrue();
        await node.GetTransportExtra().Host.Should().BeEqualTo("host.example.com");
    }

    private static ProfileItem MakeWsNode(string id, string security, string sni, string host)
    {
        var node = new ProfileItem
        {
            IndexId = id,
            ConfigType = EConfigType.VLESS,
            CoreType = ECoreType.Xray,
            Address = "203.0.113.10",
            Port = 443,
            Password = "00000000-0000-0000-0000-000000000000",
            Network = nameof(ETransport.ws),
            StreamSecurity = security,
            Sni = sni
        };
        node.SetTransportExtra(new TransportExtraItem
        {
            Host = host,
            Path = "/ws"
        });
        return node;
    }
}
