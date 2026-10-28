namespace ServiceLib.Manager;

public sealed class DomainCandidateResolverManager
{
    public static readonly TimeSpan CandidateTimeout = TimeSpan.FromSeconds(15);

    private const string CatalogFileName = "domain-candidates.json";
    private const string CacheFileName = "domain-resolver-cache.json";
    private static readonly Lazy<DomainCandidateResolverManager> _instance = new(() => new());

    private readonly object _sync = new();
    private readonly string? _catalogPath;
    private readonly string? _cachePath;
    private List<DomainCandidateCacheEntry>? _cache;

    public static DomainCandidateResolverManager Instance => _instance.Value;

    public DomainCandidateResolverManager(string? catalogPath = null, string? cachePath = null)
    {
        _catalogPath = catalogPath;
        _cachePath = cachePath;
    }

    public IReadOnlyList<DomainResolverTarget> GetTargets(ProfileItem node)
    {
        var targets = new List<DomainResolverTarget>();
        var transport = node.GetTransportExtra();
        var network = node.GetNetwork();
        var transportClass = GetTransportClass(node);

        // REALITY stays node-native in P6. The host resolver does not rewrite its serverName.
        if (string.Equals(node.StreamSecurity, Global.StreamSecurity, StringComparison.OrdinalIgnoreCase))
        {
            var tags = node.ConfigType == EConfigType.MASQUE
                ? new[] { "tls", "masque", "h2", "h3" }
                : new[] { "tls" };

            targets.Add(new DomainResolverTarget
            {
                Field = DomainCandidateField.Sni,
                DisplayName = node.ConfigType == EConfigType.MASQUE ? "MASQUE SNI" : "TLS SNI",
                CurrentValue = node.Sni ?? string.Empty,
                TransportClass = transportClass,
                Tags = tags
            });
        }

        if (network is nameof(ETransport.ws) or nameof(ETransport.httpupgrade) or nameof(ETransport.xhttp)
            || (network == nameof(ETransport.raw)
                && string.Equals(transport.RawHeaderType, Global.RawHeaderHttp, StringComparison.OrdinalIgnoreCase)))
        {
            targets.Add(new DomainResolverTarget
            {
                Field = DomainCandidateField.Host,
                DisplayName = "Host / authority",
                CurrentValue = transport.Host ?? string.Empty,
                TransportClass = transportClass,
                Tags = new[] { "front-candidate", "tls", "h2" }
            });
        }

        if (network == nameof(ETransport.grpc))
        {
            targets.Add(new DomainResolverTarget
            {
                Field = DomainCandidateField.GrpcAuthority,
                DisplayName = "gRPC authority",
                CurrentValue = transport.GrpcAuthority ?? string.Empty,
                TransportClass = transportClass,
                Tags = new[] { "front-candidate", "h2", "tls" }
            });
        }

        return targets;
    }

    public bool CanResolve(ProfileItem node)
    {
        if (node.ConfigType is EConfigType.SlipNet or EConfigType.Custom or EConfigType.Outbound)
        {
            return false;
        }

        return GetTargets(node).Count > 0;
    }

    public IReadOnlyList<ConnectionCapabilityItem> GetCapabilitySummary(ProfileItem? node)
    {
        var targets = node is null ? [] : GetTargets(node);
        var hasFrontField = targets.Any(x => x.Field is DomainCandidateField.Host or DomainCandidateField.GrpcAuthority);
        var realityActive = node?.StreamSecurity == Global.StreamSecurityReality;
        var ipv6Active = node is not null
            && IPAddress.TryParse(node.Address, out var ip)
            && ip.AddressFamily == AddressFamily.InterNetworkV6;

        return
        [
            new()
            {
                Name = "Direct REALITY",
                Status = realityActive ? "Active · node-native" : "Node-native",
                Detail = "REALITY remains a property of the node and is not exposed as a bypass preset."
            },
            new()
            {
                Name = "MASQUE",
                Status = node?.ConfigType == EConfigType.MASQUE ? "Active · native core" : "Available · native core",
                Detail = "The pinned Windows client has native MASQUE config generation. User-supplied credentials/config are required; no private WARP identity is bundled."
            },
            new()
            {
                Name = "Explicit MASQUE H2 selector",
                Status = "Unavailable at this pin",
                Detail = "The current Windows profile/core model exposes MASQUE but no explicit H2 transport selector, so P6 does not invent one."
            },
            new()
            {
                Name = "Front domain / Host",
                Status = hasFrontField ? "Resolver-supported on this node" : "Configuration-specific",
                Detail = "Only transports with a real Host/authority field are eligible; it is never a universal bypass toggle."
            },
            new()
            {
                Name = "IPv6 origin",
                Status = ipv6Active ? "Active · node configuration" : "Configuration-specific",
                Detail = "IPv6 origin is represented by the node address/configuration, not by a universal bypass profile."
            },
            new()
            {
                Name = "Personal REALITY parent tunnel",
                Status = "Not exposed",
                Detail = "No product toggle is shown until a separate bounded live validation proves the chained path."
            }
        ];
    }

    public IReadOnlyList<DomainCandidatePlanItem> BuildCandidatePlan(
        ProfileItem node,
        DomainResolverTarget target,
        string? manualCandidate = null)
    {
        EnsureTargetSupported(node, target.Field);

        var plan = new List<DomainCandidatePlanItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cache = GetCacheSnapshot();

        void Add(string? value, string source)
        {
            if (value.IsNullOrEmpty())
            {
                return;
            }

            var candidate = NormalizeCandidate(value!);
            if (candidate is null || !seen.Add(candidate))
            {
                return;
            }

            plan.Add(new DomainCandidatePlanItem { Candidate = candidate, Source = source });
        }

        foreach (var entry in cache
                     .Where(x => x.NodeId == node.IndexId
                                 && x.TransportClass == target.TransportClass
                                 && x.Field == target.Field
                                 && x.LastResult == DomainCandidateStatus.Pass)
                     .OrderByDescending(x => x.LastVerifiedUtc))
        {
            Add(entry.Candidate, "last PASS");
        }

        foreach (var entry in cache
                     .Where(x => x.TransportClass == target.TransportClass
                                 && x.Field == target.Field
                                 && x.LastResult == DomainCandidateStatus.Pass)
                     .OrderByDescending(x => x.SuccessCount)
                     .ThenByDescending(x => x.LastVerifiedUtc))
        {
            Add(entry.Candidate, "local success");
        }

        Add(target.CurrentValue, "current value");

        if (!manualCandidate.IsNullOrEmpty())
        {
            var normalizedManual = NormalizeCandidate(manualCandidate!);
            if (normalizedManual is null)
            {
                throw new InvalidDataException("Manual candidate must be a hostname.");
            }
            Add(normalizedManual, "manual");
        }

        foreach (var entry in LoadCatalog()
                     .Where(x => x.Tags.Count == 0
                                 || x.Tags.Any(tag => target.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)))
                     .OrderBy(x => x.Priority)
                     .ThenBy(x => x.Domain, StringComparer.OrdinalIgnoreCase))
        {
            Add(entry.Domain, $"catalog · {entry.Source}");
        }

        return plan;
    }

    public ProfileItem CreateCandidateCopy(ProfileItem node, DomainCandidateField field, string candidate)
    {
        EnsureTargetSupported(node, field);
        var normalized = NormalizeCandidate(candidate)
            ?? throw new InvalidDataException("Candidate must be a hostname.");

        var copy = JsonUtils.DeepCopy(node)
            ?? throw new InvalidDataException("Could not create a temporary node copy.");

        switch (field)
        {
            case DomainCandidateField.Sni:
                copy.Sni = normalized;
                break;

            case DomainCandidateField.Host:
                copy.SetTransportExtra(copy.GetTransportExtra() with { Host = normalized });
                break;

            case DomainCandidateField.GrpcAuthority:
                copy.SetTransportExtra(copy.GetTransportExtra() with { GrpcAuthority = normalized });
                break;

            default:
                throw new InvalidDataException("Unsupported domain resolver field.");
        }

        return copy;
    }

    public async Task<ProfileItem> ApplyCandidateAsync(
        ProfileItem node,
        DomainResolverTarget target,
        DomainCandidateResult result)
    {
        if (result.Status != DomainCandidateStatus.Pass || !result.FullVerified)
        {
            throw new InvalidOperationException("Only a fully verified PASS result can be applied.");
        }

        EnsureTargetSupported(node, target.Field);
        var updated = CreateCandidateCopy(node, target.Field, result.Candidate);
        if (await ConfigHandler.AddServer(AppManager.Instance.Config, updated) != 0)
        {
            throw new InvalidOperationException("The selected domain could not be applied to the node.");
        }

        return await AppManager.Instance.GetProfileItem(node.IndexId)
            ?? throw new InvalidOperationException("The updated node could not be reloaded.");
    }

    public async Task<DomainResolverRunResult> RunAsync(
        ProfileItem node,
        DomainResolverTarget target,
        string? manualCandidate,
        CancellationToken cancellationToken)
    {
        EnsureTargetSupported(node, target.Field);

        var plan = BuildCandidatePlan(node, target, manualCandidate);
        var config = AppManager.Instance.Config;
        var wasRunning = CoreManager.Instance.IsRunning;
        var activeNode = wasRunning ? await ConfigHandler.GetDefaultServer(config) : null;
        var strategyId = ConnectionLabManager.GetActiveStrategyId(node, config);
        var strategy = ConnectionLabManager.BuildPhase1Strategies(node)
            .FirstOrDefault(x => x.StrategyId == strategyId)
            ?? ConnectionLabManager.BuildPhase1Strategies(node).First();
        var testConfig = ConnectionLabManager.BuildConfigForStrategy(config, strategy);
        var bypassProfileId = strategy.EffectiveBypassProfileId;
        var usesZapret = BypassProfileManager.IsZapret2Profile(bypassProfileId);
        var ownsZapret = false;

        if (plan.Count == 0)
        {
            return new DomainResolverRunResult([], 0, 0, wasRunning, "No resolver candidates were discovered.");
        }

        if (usesZapret)
        {
            var activeStrategy = activeNode is null
                ? string.Empty
                : ConnectionLabManager.GetActiveStrategyId(activeNode, config);
            var canReuseActiveZapret = wasRunning
                && activeNode?.IndexId == node.IndexId
                && activeStrategy == strategy.StrategyId;

            if (wasRunning && !canReuseActiveZapret)
            {
                var blocked = plan.Select(planItem => new DomainCandidateResult
                {
                    Candidate = planItem.Candidate,
                    Source = planItem.Source,
                    Status = DomainCandidateStatus.Error,
                    Evidence = "Active connection preserved: this Zapret candidate needs W2 per-flow packet-filter isolation before it can be tested without modifying shared packet state.",
                    FullVerified = false
                }).ToList();
                return new DomainResolverRunResult(
                    blocked,
                    plan.Count,
                    0,
                    true,
                    $"All {plan.Count} candidates were accounted for. Zapret candidates require W2 per-flow isolation while another active route is preserved.");
            }

            if (!wasRunning)
            {
                var start = await Zapret2Manager.Instance.StartForNodesAsync([node], bypassProfileId);
                if (!start.Success)
                {
                    var failed = plan.Select(planItem => new DomainCandidateResult
                    {
                        Candidate = planItem.Candidate,
                        Source = planItem.Source,
                        Status = DomainCandidateStatus.Error,
                        Evidence = $"Zapret test harness could not start: {start.Message}",
                        FullVerified = false
                    }).ToList();
                    return new DomainResolverRunResult(
                        failed,
                        plan.Count,
                        0,
                        false,
                        $"All {plan.Count} candidates were accounted for, but the Zapret test harness could not start.");
                }
                ownsZapret = true;
            }
        }

        IReadOnlyList<DomainCandidateResult> results;
        try
        {
            var ports = AllocateIsolatedCandidatePorts(plan.Count);
            var tasks = plan.Select((planItem, index) =>
            {
                var testNode = CreateCandidateCopy(node, target.Field, planItem.Candidate);
                return VerifyCandidateIsolatedAsync(
                    testNode,
                    target,
                    planItem,
                    testConfig,
                    ports[index],
                    cancellationToken);
            });

            results = await Task.WhenAll(tasks);
            foreach (var result in results)
            {
                RecordCache(node, target, result);
            }
        }
        finally
        {
            if (ownsZapret)
            {
                var stop = await Zapret2Manager.Instance.StopAsync();
                if (!stop.Success)
                {
                    Logging.SaveLog($"Domain Resolver Zapret cleanup warning: {stop.Message}");
                }
            }
        }

        var fullVerificationCount = results.Count(x => x.FullVerified);
        var summary = results.Any(x => x.Status == DomainCandidateStatus.Pass)
            ? $"All {plan.Count} discovered candidates were dispatched concurrently. Select a PASS result and choose Use to change the node."
            : $"All {plan.Count} discovered candidates were dispatched concurrently; no PASS result was found.";

        if (wasRunning)
        {
            summary += " Existing active connection was left running and was not restarted.";
        }

        return new DomainResolverRunResult(
            results,
            plan.Count,
            fullVerificationCount,
            wasRunning,
            summary);
    }

    private static async Task<DomainCandidateResult> VerifyCandidateIsolatedAsync(
        ProfileItem testNode,
        DomainResolverTarget target,
        DomainCandidatePlanItem planItem,
        Config testConfig,
        int localPort,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        using var candidateCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        candidateCts.CancelAfter(CandidateTimeout);
        ProcessService? processService = null;

        try
        {
            processService = await CoreManager.Instance.LoadCoreConfigIsolatedTest(testConfig, testNode, localPort);
            candidateCts.Token.ThrowIfCancellationRequested();
            if (processService is null or { HasExited: true })
            {
                return Failure(
                    DomainCandidateStatus.Error,
                    "Candidate test harness could not start an isolated core.",
                    false);
            }

            if (!await WaitForCandidateSocksPortAsync(localPort, candidateCts.Token))
            {
                return Failure(
                    DomainCandidateStatus.Error,
                    "Candidate test harness did not expose its isolated SOCKS endpoint.",
                    false);
            }

            var pingMs = await ConnectionLabManager.ProbeQuickPingAsync(
                testConfig,
                localPort,
                candidateCts.Token);
            return new DomainCandidateResult
            {
                Candidate = planItem.Candidate,
                Source = planItem.Source,
                Status = pingMs > 0 ? DomainCandidateStatus.Pass : DomainCandidateStatus.Fail,
                ElapsedMs = pingMs > 0 ? pingMs : stopwatch.ElapsedMilliseconds,
                Evidence = pingMs > 0
                    ? "HTTPS egress succeeded through this candidate's isolated tunnel."
                    : "The isolated tunnel became ready, but real HTTPS egress did not produce a usable response.",
                FullVerified = true
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return new DomainCandidateResult
            {
                Candidate = planItem.Candidate,
                Source = planItem.Source,
                Status = DomainCandidateStatus.Timeout,
                ElapsedMs = stopwatch.ElapsedMilliseconds,
                Evidence = "Candidate reached its 15 second dead-connection timeout; other candidates continue independently.",
                FullVerified = true
            };
        }
        catch (Exception ex)
        {
            Logging.SaveLog($"Domain Resolver isolated field={target.Field}", ex);
            return Failure(
                DomainCandidateStatus.Error,
                $"Candidate test harness failed ({ex.GetType().Name}).",
                false);
        }
        finally
        {
            if (processService is not null)
            {
                await processService.StopAsync();
                processService.Dispose();
            }
        }

        DomainCandidateResult Failure(
            DomainCandidateStatus status,
            string evidence,
            bool fullVerified)
        {
            return new DomainCandidateResult
            {
                Candidate = planItem.Candidate,
                Source = planItem.Source,
                Status = status,
                ElapsedMs = stopwatch.ElapsedMilliseconds,
                Evidence = evidence,
                FullVerified = fullVerified
            };
        }
    }

    private static IReadOnlyList<int> AllocateIsolatedCandidatePorts(int count)
    {
        var ports = new List<int>(count);
        var next = Math.Max(1024, AppManager.Instance.GetLocalPort(EInboundProtocol.speedtest) + 512);
        for (var i = 0; i < count; i++)
        {
            var port = Utils.GetFreePort(next);
            while (ports.Contains(port))
            {
                port = Utils.GetFreePort(port + 1);
            }
            ports.Add(port);
            next = port + 1;
        }
        return ports;
    }

    private static async Task<bool> WaitForCandidateSocksPortAsync(
        int port,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var tcp = new TcpClient();
                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attemptCts.CancelAfter(TimeSpan.FromMilliseconds(100));
                await tcp.ConnectAsync(Global.Loopback, port, attemptCts.Token);
                return true;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
            }
            catch (SocketException)
            {
            }

            await Task.Delay(25, cancellationToken);
        }

        return false;
    }

    private void RecordCache(ProfileItem node, DomainResolverTarget target, DomainCandidateResult result)
    {
        if (!result.FullVerified || result.Status == DomainCandidateStatus.NotVerified)
        {
            return;
        }

        lock (_sync)
        {
            EnsureCacheLoaded();
            var entry = _cache!.FirstOrDefault(x =>
                x.NodeId == node.IndexId
                && x.TransportClass == target.TransportClass
                && x.Field == target.Field
                && string.Equals(x.Candidate, result.Candidate, StringComparison.OrdinalIgnoreCase));

            if (entry is null)
            {
                entry = new DomainCandidateCacheEntry
                {
                    NodeId = node.IndexId,
                    TransportClass = target.TransportClass,
                    Field = target.Field,
                    Candidate = result.Candidate
                };
                _cache.Add(entry);
            }

            entry.LastResult = result.Status;
            entry.LastVerifiedUtc = DateTime.UtcNow;
            if (result.Status == DomainCandidateStatus.Pass)
            {
                entry.SuccessCount++;
            }

            SaveCache();
        }
    }

    private IReadOnlyList<DomainCandidateCatalogEntry> LoadCatalog()
    {
        var path = _catalogPath ?? Utils.GetBaseDirectory(CatalogFileName);
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            var catalog = JsonSerializer.Deserialize<DomainCandidateCatalog>(
                File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (catalog?.Schema != "v2app.domain-candidates/v1")
            {
                return [];
            }

            return catalog.Candidates
                .Where(x => NormalizeCandidate(x.Domain) is not null)
                .ToList();
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Domain Resolver catalog load", ex);
            return [];
        }
    }

    private List<DomainCandidateCacheEntry> GetCacheSnapshot()
    {
        lock (_sync)
        {
            EnsureCacheLoaded();
            return _cache!.Select(JsonUtils.DeepCopy)
                .Where(x => x is not null)
                .Select(x => x!)
                .ToList();
        }
    }

    private void EnsureCacheLoaded()
    {
        if (_cache is not null)
        {
            return;
        }

        var path = _cachePath ?? Utils.GetConfigPath(CacheFileName);
        if (!File.Exists(path))
        {
            _cache = [];
            return;
        }

        try
        {
            _cache = JsonSerializer.Deserialize<List<DomainCandidateCacheEntry>>(
                File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Domain Resolver cache load", ex);
            _cache = [];
        }
    }

    private void SaveCache()
    {
        var path = _cachePath ?? Utils.GetConfigPath(CacheFileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(
            path,
            JsonSerializer.Serialize(_cache, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void EnsureTargetSupported(ProfileItem node, DomainCandidateField field)
    {
        if (!GetTargets(node).Any(x => x.Field == field))
        {
            throw new InvalidOperationException("This field is not supported by Domain Resolver for the selected node.");
        }
    }

    private static string GetTransportClass(ProfileItem node)
    {
        return $"{node.ConfigType}:{node.GetNetwork()}:{node.StreamSecurity}".ToLowerInvariant();
    }

    private static string? NormalizeCandidate(string candidate)
    {
        var value = candidate.Trim().TrimEnd('.');
        if (value.Length == 0
            || value.Contains("://", StringComparison.Ordinal)
            || value.Contains('/')
            || value.Contains(' ')
            || Uri.CheckHostName(value) != UriHostNameType.Dns)
        {
            return null;
        }

        return value.ToLowerInvariant();
    }
}
