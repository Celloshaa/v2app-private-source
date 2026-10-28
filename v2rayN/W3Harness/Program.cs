using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using ServiceLib;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;

namespace V2App.W3Harness;

internal static class Program
{
    private const int Repetitions = 3;
    private static readonly TimeSpan DnsDeadline = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ProbeDeadline = TimeSpan.FromSeconds(5);

    public static async Task<int> Main(string[] args)
    {
        var options = Parse(args);
        if (!AppManager.Instance.InitApp())
        {
            Console.Error.WriteLine("W3HARNESS: InitApp failed.");
            return 2;
        }

        var profiles = (await AppManager.Instance.ProfileItems(string.Empty) ?? [])
            .Where(IsDomainProfile)
            .OrderBy(x => x.Remarks, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (profiles.Count == 0)
        {
            Console.Error.WriteLine("W3HARNESS: no domain profiles found.");
            return 3;
        }

        var activeStateCopy = CopyActiveStateIfRequested(options.ActiveStateSource);
        var before = SnapshotProcesses();
        try
        {
            if (!string.IsNullOrWhiteSpace(options.RepairFrom))
            {
                var repairs = await RunZapretRepairsAsync(options.RepairFrom, profiles, options.CancellationToken);
                await WaitForOwnedProcessesToDrainAsync(TimeSpan.FromSeconds(2));
                var repairAfter = SnapshotProcesses();
                var repairResidue = SnapshotResidue(before);
                var repairReport = new
                {
                    StartedUtc = options.StartedUtc,
                    FinishedUtc = DateTimeOffset.UtcNow,
                    RepairSource = Path.GetFullPath(options.RepairFrom),
                    Results = repairs,
                    ProcessBefore = before,
                    ProcessAfter = repairAfter,
                    Residue = repairResidue
                };
                var repairOutput = Path.GetFullPath(options.Output);
                Directory.CreateDirectory(Path.GetDirectoryName(repairOutput)!);
                await File.WriteAllTextAsync(repairOutput, JsonSerializer.Serialize(repairReport, new JsonSerializerOptions { WriteIndented = true }));
                Console.WriteLine($"W3HARNESS_REPAIR_RESULT {repairOutput}");
                return repairResidue.NewOwnedPids.Count == 0 && repairResidue.OwnedFiles.Count == 0 ? 0 : 5;
            }

            if (options.HappyOnly)
            {
                var happy = await RunHappyEyeballsMatrixAsync(profiles, options.CancellationToken);
                await WaitForOwnedProcessesToDrainAsync(TimeSpan.FromSeconds(2));
                var happyAfter = SnapshotProcesses();
                var happyResidue = SnapshotResidue(before);
                var happyReport = new
                {
                    StartedUtc = options.StartedUtc,
                    FinishedUtc = DateTimeOffset.UtcNow,
                    Results = happy,
                    ProcessBefore = before,
                    ProcessAfter = happyAfter,
                    Residue = happyResidue
                };
                var happyOutput = Path.GetFullPath(options.Output);
                Directory.CreateDirectory(Path.GetDirectoryName(happyOutput)!);
                await File.WriteAllTextAsync(happyOutput, JsonSerializer.Serialize(happyReport, new JsonSerializerOptions { WriteIndented = true }));
                Console.WriteLine($"W3HARNESS_HAPPY_RESULT {happyOutput}");
                return happyResidue.NewOwnedPids.Count == 0 && happyResidue.OwnedFiles.Count == 0 ? 0 : 5;
            }

            var resolvers = BuildResolvers(AppManager.Instance.Config);
            var domains = profiles.Select(x => x.Address).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var dnsResults = await ResolveMatrixAsync(resolvers, domains, options.CancellationToken);

            var answers = BuildAnswerMap(dnsResults);
            var exactCandidates = profiles
                .SelectMany(profile => answers.TryGetValue(profile.Address, out var ips)
                    ? ips.Select(ip => new ExactCandidate(profile, ip))
                    : [])
                .ToList();

            var directResults = await RunDirectExactMatrixAsync(exactCandidates, options.CancellationToken);
            var zapretResults = await RunZapretExactMatrixAsync(exactCandidates, options.CancellationToken);
            var happyResults = await RunHappyEyeballsMatrixAsync(profiles, options.CancellationToken);

            await WaitForOwnedProcessesToDrainAsync(TimeSpan.FromSeconds(2));
            var after = SnapshotProcesses();
            var residue = SnapshotResidue(before);

            var report = new
            {
                StartedUtc = options.StartedUtc,
                FinishedUtc = DateTimeOffset.UtcNow,
                Profiles = profiles.Select(x => new { x.IndexId, x.Remarks, x.Address, x.Port, Network = x.GetNetwork(), x.StreamSecurity, x.Sni }).ToList(),
                Resolvers = resolvers,
                Dns = dnsResults,
                ResolverAnswerAttribution = answers.ToDictionary(
                    x => x.Key,
                    x => x.Value.Select(ip => new
                    {
                        Address = ip.Address.ToString(),
                        Family = ip.Address.AddressFamily.ToString(),
                        ResolverIds = ip.ResolverIds.Order(StringComparer.Ordinal).ToArray()
                    }).ToArray(),
                    StringComparer.OrdinalIgnoreCase),
                ExactDirect = directResults,
                ExactZapretControls = zapretResults,
                HappyEyeballs = happyResults,
                ProcessBefore = before,
                ProcessAfter = after,
                Residue = residue,
                Notes = new[]
                {
                    "DNS lookup time is recorded separately and is never labeled tunnel latency.",
                    "Exact-IP probes preserve original SNI/transport authority while replacing only the physical endpoint.",
                    "Zapret-dependent exact-IP probes use only the W2 historical r260 control and conservative r1 anchor; the 73-strategy dimension is not repeated.",
                    "Happy-Eyeballs comparison is run on profiles whose preferred bypass is Direct, because W2 relay exact-IP isolation intentionally removes Xray DNS/address racing from Zapret tests."
                }
            };

            var output = Path.GetFullPath(options.Output);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            await File.WriteAllTextAsync(output, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"W3HARNESS_RESULT {output}");

            if (residue.NewOwnedPids.Count > 0 || residue.OwnedFiles.Count > 0)
            {
                return 5;
            }
            return 0;
        }
        finally
        {
            if (activeStateCopy is not null)
            {
                TryDelete(activeStateCopy);
            }
        }
    }

    private static bool IsDomainProfile(ProfileItem node)
        => node.ConfigType != EConfigType.SlipNet
            && !string.IsNullOrWhiteSpace(node.Address)
            && !IPAddress.TryParse(node.Address, out _);

    private static IReadOnlyList<ResolverSource> BuildResolvers(Config config)
    {
        var map = new Dictionary<string, ResolverSource>(StringComparer.OrdinalIgnoreCase);

        void Add(string id, string endpoint, string transport, string provenance)
        {
            endpoint = endpoint.Trim();
            if (endpoint.Length == 0 || endpoint.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            var key = $"{transport}|{endpoint}";
            if (map.TryGetValue(key, out var existing))
            {
                map[key] = existing with { Labels = existing.Labels.Concat([id]).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray() };
            }
            else
            {
                map[key] = new(id, endpoint, transport, provenance, [id]);
            }
        }

        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up))
        {
            foreach (var dns in ni.GetIPProperties().DnsAddresses)
            {
                if (!IPAddress.IsLoopback(dns) && !dns.Equals(IPAddress.Any) && !dns.Equals(IPAddress.IPv6Any))
                {
                    Add($"system:{ni.Name}", dns.ToString(), "udp", "Active Windows interface DNS");
                }
            }
        }

        void AddList(string idPrefix, string? raw, string provenance)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            foreach (var item in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                Add($"{idPrefix}:{item}", item, item.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? "doh" : "udp", provenance);
            }
        }

        AddList("config-direct", config.SimpleDNSItem.DirectDNS, "Current V2App DirectDNS");
        AddList("config-bootstrap", config.SimpleDNSItem.BootstrapDNS, "Current V2App BootstrapDNS");
        AddList("config-remote", config.SimpleDNSItem.RemoteDNS, "Current V2App RemoteDNS");

        foreach (var raw in Global.DomainDirectDNSAddress)
        {
            AddList("builtin-direct", raw, "V2App built-in Direct DNS option");
        }
        foreach (var raw in Global.DomainRemoteDNSAddress)
        {
            AddList("builtin-remote", raw, "V2App built-in Remote DNS option");
        }

        // Regional controls requested for the current access-path research. They are controls only,
        // not product defaults, and are judged solely by measured answers/tunnel outcomes.
        foreach (var endpoint in new[]
        {
            "178.22.122.100","185.51.200.2",   // Shecan
            "10.202.10.202","10.202.10.102",  // 403
            "10.202.10.10","10.202.10.11",    // Radar
            "78.157.42.100","78.157.42.101",  // Electro
            "185.55.226.26","185.55.225.25"   // Begzar
        })
        {
            Add($"regional:{endpoint}", endpoint, "udp", "Regional resolver control");
        }

        return map.Values.OrderBy(x => x.Transport).ThenBy(x => x.Endpoint, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static async Task<IReadOnlyList<DnsMeasurement>> ResolveMatrixAsync(
        IReadOnlyList<ResolverSource> resolvers,
        IReadOnlyList<string> domains,
        CancellationToken cancellationToken)
    {
        var tasks = resolvers.SelectMany(resolver => domains.SelectMany(domain =>
            new[]
            {
                QueryResolverAsync(resolver, domain, 1, "A", cancellationToken),
                QueryResolverAsync(resolver, domain, 28, "AAAA", cancellationToken)
            })).ToArray();
        return await Task.WhenAll(tasks);
    }

    private static async Task<DnsMeasurement> QueryResolverAsync(
        ResolverSource resolver,
        string domain,
        ushort type,
        string typeName,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(DnsDeadline);
            var query = BuildDnsQuery(domain, type, out var id);
            byte[] response;
            if (resolver.Transport == "doh")
            {
                using var handler = new SocketsHttpHandler { ConnectTimeout = DnsDeadline, UseProxy = false };
                using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
                using var body = new ByteArrayContent(query);
                body.Headers.ContentType = new("application/dns-message");
                using var http = await client.PostAsync(resolver.Endpoint, body, deadline.Token);
                response = await http.Content.ReadAsByteArrayAsync(deadline.Token);
                if (!http.IsSuccessStatusCode)
                {
                    return new(resolver.Id, resolver.Labels, domain, typeName, sw.Elapsed.TotalMilliseconds, [], $"HTTP {(int)http.StatusCode}");
                }
            }
            else
            {
                if (!IPAddress.TryParse(resolver.Endpoint, out var server))
                {
                    return new(resolver.Id, resolver.Labels, domain, typeName, sw.Elapsed.TotalMilliseconds, [], "Resolver endpoint is not an IP address.");
                }
                using var udp = new UdpClient(server.AddressFamily);
                udp.Connect(server, 53);
                await udp.SendAsync(query, query.Length);
                var packet = await udp.ReceiveAsync().WaitAsync(deadline.Token);
                response = packet.Buffer;
            }
            var parsed = ParseDnsAnswers(response, id, type);
            return new(resolver.Id, resolver.Labels, domain, typeName, sw.Elapsed.TotalMilliseconds,
                parsed.Select(x => x.ToString()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(resolver.Id, resolver.Labels, domain, typeName, sw.Elapsed.TotalMilliseconds, [], "TIMEOUT");
        }
        catch (Exception ex)
        {
            return new(resolver.Id, resolver.Labels, domain, typeName, sw.Elapsed.TotalMilliseconds, [], $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    private static byte[] BuildDnsQuery(string domain, ushort type, out ushort id)
    {
        id = (ushort)RandomNumberGenerator.GetInt32(1, 65536);
        using var ms = new MemoryStream();
        void U16(ushort value) { ms.WriteByte((byte)(value >> 8)); ms.WriteByte((byte)(value & 0xFF)); }
        U16(id); U16(0x0100); U16(1); U16(0); U16(0); U16(0);
        foreach (var label in domain.TrimEnd('.').Split('.'))
        {
            var bytes = System.Text.Encoding.ASCII.GetBytes(label);
            if (bytes.Length is 0 or > 63) throw new FormatException("Invalid DNS label.");
            ms.WriteByte((byte)bytes.Length); ms.Write(bytes);
        }
        ms.WriteByte(0); U16(type); U16(1);
        return ms.ToArray();
    }

    private static IReadOnlyList<IPAddress> ParseDnsAnswers(byte[] data, ushort expectedId, ushort wantedType)
    {
        if (data.Length < 12) throw new FormatException("DNS response too short.");
        ushort U16(int o) => (ushort)((data[o] << 8) | data[o + 1]);
        if (U16(0) != expectedId) throw new FormatException("DNS transaction ID mismatch.");
        var rcode = U16(2) & 0x000F;
        if (rcode != 0) return [];
        var qd = U16(4); var an = U16(6);
        var offset = 12;
        for (var i = 0; i < qd; i++)
        {
            offset = SkipDnsName(data, offset);
            offset += 4;
        }
        var results = new List<IPAddress>();
        for (var i = 0; i < an; i++)
        {
            offset = SkipDnsName(data, offset);
            if (offset + 10 > data.Length) throw new FormatException("Truncated DNS answer.");
            var type = U16(offset); var cls = U16(offset + 2); var rdlen = U16(offset + 8);
            offset += 10;
            if (offset + rdlen > data.Length) throw new FormatException("Truncated DNS rdata.");
            if (cls == 1 && type == wantedType && ((type == 1 && rdlen == 4) || (type == 28 && rdlen == 16)))
            {
                results.Add(new IPAddress(data.AsSpan(offset, rdlen)));
            }
            offset += rdlen;
        }
        return results;
    }

    private static int SkipDnsName(byte[] data, int offset)
    {
        while (offset < data.Length)
        {
            var length = data[offset];
            if (length == 0) return offset + 1;
            if ((length & 0xC0) == 0xC0)
            {
                if (offset + 1 >= data.Length) throw new FormatException("Truncated DNS name pointer.");
                return offset + 2;
            }
            offset += 1 + length;
        }
        throw new FormatException("Truncated DNS name.");
    }

    private static Dictionary<string, IReadOnlyList<AnswerAttribution>> BuildAnswerMap(IReadOnlyList<DnsMeasurement> measurements)
    {
        return measurements
            .SelectMany(m => m.Answers.Select(ip => (Measurement: m, Address: IPAddress.Parse(ip))))
            .GroupBy(x => x.Measurement.Domain, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<AnswerAttribution>)g
                    .GroupBy(x => x.Address)
                    .Select(ipGroup => new AnswerAttribution(
                        ipGroup.Key,
                        ipGroup.SelectMany(x => x.Measurement.ResolverLabels).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray()))
                    .OrderBy(x => x.Address.AddressFamily)
                    .ThenBy(x => x.Address.ToString(), StringComparer.Ordinal)
                    .ToList(),
                StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<IReadOnlyList<DirectExactResult>> RunDirectExactMatrixAsync(
        IReadOnlyList<ExactCandidate> candidates,
        CancellationToken cancellationToken)
    {
        var accumulators = candidates.ToDictionary(
            c => c.Key,
            c => new DirectAccumulator(c),
            StringComparer.Ordinal);

        foreach (var accumulator in accumulators.Values)
        {
            var exact = CloneForExactEndpoint(accumulator.Candidate.Profile, accumulator.Candidate.Answer.Address);
            accumulator.Contaminated = await Zapret2Manager.ActiveFilterMayCaptureAsync(exact);
        }

        for (var round = 0; round < Repetitions; round++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var runnable = accumulators.Values.Where(x => !x.Contaminated).ToList();
            var ports = ReserveLocalPorts(runnable.Count);
            using var gate = new SemaphoreSlim(Math.Min(16, Math.Max(1, runnable.Count)));
            var results = await Task.WhenAll(runnable.Select(async (item, i) =>
            {
                await gate.WaitAsync(cancellationToken);
                try
                {
                    return await RunDirectProbeAsync(item.Candidate, AppManager.Instance.Config, ports[i], cancellationToken);
                }
                finally
                {
                    gate.Release();
                }
            }));
            foreach (var result in results)
            {
                accumulators[result.Key].Attempts.Add(result);
            }
        }

        return accumulators.Values.Select(x => new DirectExactResult(
            x.Candidate.Profile.IndexId,
            x.Candidate.Profile.Remarks,
            x.Candidate.Profile.Address,
            x.Candidate.Answer.Address.ToString(),
            x.Candidate.Answer.Address.AddressFamily.ToString(),
            x.Candidate.Answer.ResolverIds,
            Repetitions,
            x.Contaminated ? 0 : x.Attempts.Count(a => a.Success),
            x.Contaminated ? "CONTAMINATED" : x.Attempts.Count(a => a.Success) == Repetitions ? "PASS" : "PARTIAL_OR_FAIL",
            x.Contaminated ? "Active broad Zapret2 destination filter would capture this exact endpoint; Direct was accounted for but not falsely measured." : null,
            x.Attempts.Select(a => a.ElapsedMs).ToArray()))
            .ToList();
    }

    private static async Task<IReadOnlyList<ZapretExactResult>> RunZapretRepairsAsync(
        string sourcePath,
        IReadOnlyList<ProfileItem> profiles,
        CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(Path.GetFullPath(sourcePath), cancellationToken));
        var requests = new List<(ProfileItem Profile, IPAddress Address, IReadOnlyList<string> ResolverIds, IReadOnlyList<Zapret2OptimizationStrategy> Strategies)>();
        var catalog = Zapret2OptimizationCatalog.BuildTlsForceSpace().ToDictionary(x => x.Id, StringComparer.Ordinal);
        foreach (var item in document.RootElement.GetProperty("ExactZapretControls").EnumerateArray())
        {
            var missingIds = item.GetProperty("Results").EnumerateArray()
                .Where(result => !result.GetProperty("Supported").GetBoolean())
                .Select(result => result.GetProperty("StrategyId").GetString())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (missingIds.Length == 0)
            {
                continue;
            }

            var profileId = item.GetProperty("ProfileId").GetString() ?? string.Empty;
            var profile = profiles.FirstOrDefault(x => x.IndexId == profileId)
                ?? throw new InvalidOperationException($"Repair profile not found: {profileId}");
            var address = IPAddress.Parse(item.GetProperty("Address").GetString()
                ?? throw new InvalidOperationException("Repair address is missing."));
            var resolverIds = item.GetProperty("ResolverIds").EnumerateArray()
                .Select(x => x.GetString())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x!)
                .ToArray();
            var strategies = missingIds.Select(id => catalog.TryGetValue(id, out var strategy)
                    ? strategy
                    : throw new InvalidOperationException($"Repair strategy not found: {id}"))
                .ToArray();
            requests.Add((profile, address, resolverIds, strategies));
        }

        using var gate = new SemaphoreSlim(Math.Min(4, Math.Max(1, requests.Count)));
        var tasks = requests.Select(async request =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                var exact = CloneForExactEndpoint(request.Profile, request.Address);
                var run = await Zapret2OptimizationManager.Instance.RunStrategiesAsync(
                    exact, request.Strategies, Repetitions, cancellationToken);
                return new ZapretExactResult(
                    request.Profile.IndexId,
                    request.Profile.Remarks,
                    request.Profile.Address,
                    request.Address.ToString(),
                    request.Address.AddressFamily.ToString(),
                    request.ResolverIds,
                    run.Results,
                    run.Summary);
            }
            finally
            {
                gate.Release();
            }
        });
        return await Task.WhenAll(tasks);
    }

    private static async Task<IReadOnlyList<ZapretExactResult>> RunZapretExactMatrixAsync(
        IReadOnlyList<ExactCandidate> candidates,
        CancellationToken cancellationToken)
    {
        var selected = Zapret2OptimizationCatalog.BuildTlsForceSpace()
            .Where(x => x.Id is "w2:tcpseg-pos-0-midsld-r1" or "w2:tcpseg-pos-0-midsld-r260")
            .OrderBy(x => x.Id, StringComparer.Ordinal)
            .ToList();
        if (selected.Count != 2)
        {
            throw new InvalidOperationException("W3 could not resolve the two evidence-backed W2 control strategies.");
        }

        var relevant = candidates
            .Where(c => BypassProfileManager.IsZapret2Profile(BypassProfileManager.Instance.GetPreferredProfileId(c.Profile.IndexId)))
            .ToList();

        // Four candidate workers x two W2 controls = at most eight simultaneous Zapret quality
        // and throughput probes. This stays inside the empirically verified W2 fairness envelope
        // (quality 16 / throughput 8) while every candidate remains accounted for.
        using var gate = new SemaphoreSlim(Math.Min(4, Math.Max(1, relevant.Count)));
        var tasks = relevant.Select(async candidate =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                var exact = CloneForExactEndpoint(candidate.Profile, candidate.Answer.Address);
                var run = await Zapret2OptimizationManager.Instance.RunStrategiesAsync(
                    exact, selected, Repetitions, cancellationToken);
                return new ZapretExactResult(
                    candidate.Profile.IndexId,
                    candidate.Profile.Remarks,
                    candidate.Profile.Address,
                    candidate.Answer.Address.ToString(),
                    candidate.Answer.Address.AddressFamily.ToString(),
                    candidate.Answer.ResolverIds,
                    run.Results,
                    run.Summary);
            }
            finally
            {
                gate.Release();
            }
        });
        return await Task.WhenAll(tasks);
    }

    private static async Task<IReadOnlyList<HappyResult>> RunHappyEyeballsMatrixAsync(
        IReadOnlyList<ProfileItem> profiles,
        CancellationToken cancellationToken)
    {
        // Happy-Eyeballs is a Direct/Xray address-racing question. Test every domain profile
        // whose current active broad Zapret filter does not capture it; preference is not used as
        // a reason to skip a profile, because W3 needs a truthful Direct control where possible.
        var directProfiles = profiles.ToList();
        var modes = new[]
        {
            new HappyMode("asis-native", "AsIs", false, false),
            new HappyMode("useip-he-v4first", "UseIP", true, false),
            new HappyMode("useip-he-v6first", "UseIP", true, true),
            new HappyMode("useipv4", "UseIPv4", false, false),
            new HappyMode("useipv6", "UseIPv6", false, true)
        };
        var accumulators = directProfiles.SelectMany(profile => modes.Select(mode => new HappyAccumulator(profile, mode)))
            .ToDictionary(x => x.Key, StringComparer.Ordinal);

        foreach (var item in accumulators.Values)
        {
            item.Contaminated = await Zapret2Manager.ActiveFilterMayCaptureAsync(item.Profile);
        }

        for (var round = 0; round < Repetitions; round++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var runnable = accumulators.Values.Where(x => !x.Contaminated).ToList();
            var ports = ReserveLocalPorts(runnable.Count);
            using var gate = new SemaphoreSlim(Math.Min(16, Math.Max(1, runnable.Count)));
            var results = await Task.WhenAll(runnable.Select(async (item, i) =>
            {
                await gate.WaitAsync(cancellationToken);
                try
                {
                    return await RunHappyProbeAsync(item.Profile, item.Mode, ports[i], cancellationToken);
                }
                finally
                {
                    gate.Release();
                }
            }));
            foreach (var result in results)
            {
                accumulators[result.Key].Attempts.Add(result);
            }
        }

        return accumulators.Values.Select(x => new HappyResult(
            x.Profile.IndexId, x.Profile.Remarks, x.Profile.Address, x.Mode.Id, x.Mode.DomainStrategy,
            x.Mode.HappyEyeballs, x.Mode.PrioritizeIPv6, Repetitions,
            x.Contaminated ? 0 : x.Attempts.Count(a => a.Success),
            x.Contaminated ? "CONTAMINATED" : x.Attempts.Count(a => a.Success) == Repetitions ? "PASS" : "PARTIAL_OR_FAIL",
            x.Attempts.Select(a => a.ElapsedMs).ToArray(),
            Median(x.Attempts.Where(a => a.Success).Select(a => a.ElapsedMs).ToArray()),
            Jitter(x.Attempts.Where(a => a.Success).Select(a => a.ElapsedMs).ToArray())))
            .ToList();
    }

    private static async Task<ProbeAttempt> RunDirectProbeAsync(
        ExactCandidate candidate,
        Config baseConfig,
        int localPort,
        CancellationToken cancellationToken)
    {
        var exact = CloneForExactEndpoint(candidate.Profile, candidate.Answer.Address);
        var config = JsonUtils.DeepCopy(baseConfig) ?? throw new InvalidOperationException("Could not clone config.");
        config.TunModeItem.EnableTun = false;
        return await RunIsolatedProbeAsync(candidate.Key, exact, config, localPort, cancellationToken);
    }

    private static async Task<ProbeAttempt> RunHappyProbeAsync(
        ProfileItem profile,
        HappyMode mode,
        int localPort,
        CancellationToken cancellationToken)
    {
        var config = JsonUtils.DeepCopy(AppManager.Instance.Config) ?? throw new InvalidOperationException("Could not clone config.");
        config.TunModeItem.EnableTun = false;
        config.SimpleDNSItem.BlockAAAAQuery = false;
        config.SimpleDNSItem.Strategy4ProxyDial = mode.DomainStrategy;
        config.SimpleDNSItem.EnableHappyEyeballs = mode.HappyEyeballs;
        config.HappyEyeballs4RayItem.TryDelayMs = 250;
        config.HappyEyeballs4RayItem.PrioritizeIPv6 = mode.PrioritizeIPv6;
        config.HappyEyeballs4RayItem.Interleave = 1;
        config.HappyEyeballs4RayItem.MaxConcurrentTry = 4;
        return await RunIsolatedProbeAsync($"{profile.IndexId}|{mode.Id}", profile, config, localPort, cancellationToken);
    }

    private static async Task<ProbeAttempt> RunIsolatedProbeAsync(
        string key,
        ProfileItem node,
        Config config,
        int localPort,
        CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(ProbeDeadline);
        var sw = Stopwatch.StartNew();
        ServiceLib.Services.ProcessService? process = null;
        try
        {
            process = await CoreManager.Instance.LoadCoreConfigIsolatedTest(config, node, localPort);
            if (process is null or { HasExited: true })
            {
                return new(key, false, sw.Elapsed.TotalMilliseconds, "ERROR: isolated core did not start.");
            }
            if (!await WaitForSocksPortAsync(localPort, deadline.Token))
            {
                return new(key, false, sw.Elapsed.TotalMilliseconds, "ERROR: SOCKS listener not ready.");
            }
            var elapsed = await ConnectionLabManager.ProbeQuickPingAsync(config, localPort, deadline.Token);
            return elapsed > 0
                ? new(key, true, elapsed, null)
                : new(key, false, sw.Elapsed.TotalMilliseconds, "FAIL: no proxied HTTP response.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(key, false, sw.Elapsed.TotalMilliseconds, "TIMEOUT");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new(key, false, sw.Elapsed.TotalMilliseconds, $"ERROR: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            if (process is not null)
            {
                try { await process.StopAsync(); } catch { }
                process.Dispose();
            }
        }
    }

    private static async Task<bool> WaitForSocksPortAsync(int port, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var tcp = new TcpClient();
                using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attempt.CancelAfter(TimeSpan.FromMilliseconds(100));
                await tcp.ConnectAsync(IPAddress.Loopback, port, attempt.Token);
                return true;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
            catch (SocketException) { }
            await Task.Delay(25, cancellationToken);
        }
        return false;
    }

    private static ProfileItem CloneForExactEndpoint(ProfileItem source, IPAddress endpoint)
    {
        var clone = JsonUtils.DeepCopy(source) ?? throw new InvalidOperationException("Could not clone profile.");
        var originalAddress = source.Address;
        var transport = clone.GetTransportExtra();
        if ((clone.StreamSecurity == Global.StreamSecurity || clone.StreamSecurity == Global.StreamSecurityReality)
            && clone.Sni.IsNullOrEmpty())
        {
            clone.Sni = originalAddress;
        }
        transport = clone.GetNetwork() switch
        {
            nameof(ETransport.ws) or nameof(ETransport.httpupgrade) or nameof(ETransport.xhttp)
                when transport.Host.IsNullOrEmpty() => transport with { Host = originalAddress },
            nameof(ETransport.grpc) when transport.GrpcAuthority.IsNullOrEmpty()
                => transport with { GrpcAuthority = originalAddress },
            _ => transport
        };
        clone.Address = endpoint.ToString();
        clone.SetTransportExtra(transport);
        return clone;
    }

    private static int[] ReserveLocalPorts(int count)
    {
        var listeners = new List<TcpListener>(count);
        try
        {
            for (var i = 0; i < count; i++)
            {
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                listeners.Add(listener);
            }
            return listeners.Select(x => ((IPEndPoint)x.LocalEndpoint).Port).ToArray();
        }
        finally
        {
            foreach (var listener in listeners) listener.Stop();
        }
    }

    private static double? Median(double[] values)
    {
        if (values.Length == 0) return null;
        Array.Sort(values);
        var m = values.Length / 2;
        return values.Length % 2 == 0 ? (values[m - 1] + values[m]) / 2d : values[m];
    }

    private static double? Jitter(double[] values)
    {
        if (values.Length < 2) return values.Length == 1 ? 0 : null;
        var avg = values.Average();
        return Math.Sqrt(values.Sum(x => Math.Pow(x - avg, 2)) / values.Length);
    }

    private static string? CopyActiveStateIfRequested(string? source)
    {
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source)) return null;
        var target = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "guiConfigs", "zapret2-helper-state.json");
        File.Copy(source, target, true);
        return target;
    }

    private static async Task WaitForOwnedProcessesToDrainAsync(TimeSpan deadline)
    {
        var stopAt = DateTimeOffset.UtcNow + deadline;
        while (DateTimeOffset.UtcNow < stopAt)
        {
            if (!SnapshotProcesses().Processes.Any(x => x.Owned))
            {
                return;
            }
            await Task.Delay(100, CancellationToken.None);
        }
    }

    private static ProcessSnapshot SnapshotProcesses()
    {
        var baseDir = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar);
        var items = new List<ProcessInfo>();
        foreach (var name in new[] { "v2rayN", "xray", "winws2", "v2rayN.Zapret2Helper" })
        {
            foreach (var p in Process.GetProcessesByName(name))
            {
                using (p)
                {
                    try
                    {
                        var path = p.MainModule?.FileName ?? string.Empty;
                        items.Add(new(p.Id, name, path, path.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)));
                    }
                    catch { items.Add(new(p.Id, name, string.Empty, false)); }
                }
            }
        }
        return new(items);
    }

    private static ResidueSnapshot SnapshotResidue(ProcessSnapshot before)
    {
        var baseline = before.Processes.Where(x => x.Owned).Select(x => x.Pid).ToHashSet();
        var after = SnapshotProcesses();
        var newOwned = after.Processes.Where(x => x.Owned && !baseline.Contains(x.Pid)).Select(x => x.Pid).Order().ToArray();
        var configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "guiConfigs");
        var files = Directory.Exists(configDir)
            ? Directory.GetFiles(configDir, "zapret2-w2-*", SearchOption.TopDirectoryOnly).Select(Path.GetFileName).Where(x => x is not null).Order().ToArray()!
            : [];
        return new(newOwned, files);
    }

    private static Options Parse(string[] args)
    {
        var output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "evidence", $"w3-live-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
        string? active = null;
        string? repairFrom = null;
        var happyOnly = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--output" when i + 1 < args.Length: output = args[++i]; break;
                case "--active-state-source" when i + 1 < args.Length: active = args[++i]; break;
                case "--repair-from" when i + 1 < args.Length: repairFrom = args[++i]; break;
                case "--happy-only": happyOnly = true; break;
                default: throw new ArgumentException($"Unknown/incomplete argument: {args[i]}");
            }
        }
        return new(output, active, repairFrom, happyOnly, DateTimeOffset.UtcNow, CancellationToken.None);
    }

    private static void TryDelete(string path) { try { File.Delete(path); } catch { } }

    private sealed record Options(string Output, string? ActiveStateSource, string? RepairFrom, bool HappyOnly, DateTimeOffset StartedUtc, CancellationToken CancellationToken);
    private sealed record ResolverSource(string Id, string Endpoint, string Transport, string Provenance, IReadOnlyList<string> Labels);
    private sealed record DnsMeasurement(string ResolverId, IReadOnlyList<string> ResolverLabels, string Domain, string Type, double ElapsedMs, IReadOnlyList<string> Answers, string? Error);
    private sealed record AnswerAttribution(IPAddress Address, IReadOnlyList<string> ResolverIds);
    private sealed record ExactCandidate(ProfileItem Profile, AnswerAttribution Answer)
    {
        public string Key => $"{Profile.IndexId}|{Answer.Address}";
    }
    private sealed record ProbeAttempt(string Key, bool Success, double ElapsedMs, string? Evidence);
    private sealed class DirectAccumulator(ExactCandidate candidate)
    {
        public ExactCandidate Candidate { get; } = candidate;
        public bool Contaminated { get; set; }
        public List<ProbeAttempt> Attempts { get; } = [];
    }
    private sealed record DirectExactResult(string ProfileId, string Remarks, string Domain, string Address, string Family, IReadOnlyList<string> ResolverIds, int Attempts, int Successes, string Status, string? Evidence, IReadOnlyList<double> ElapsedMs);
    private sealed record ZapretExactResult(string ProfileId, string Remarks, string Domain, string Address, string Family, IReadOnlyList<string> ResolverIds, IReadOnlyList<ServiceLib.Models.Dto.Zapret2OptimizationResult> Results, string Summary);
    private sealed record HappyMode(string Id, string DomainStrategy, bool HappyEyeballs, bool PrioritizeIPv6);
    private sealed class HappyAccumulator(ProfileItem profile, HappyMode mode)
    {
        public ProfileItem Profile { get; } = profile;
        public HappyMode Mode { get; } = mode;
        public string Key => $"{Profile.IndexId}|{Mode.Id}";
        public bool Contaminated { get; set; }
        public List<ProbeAttempt> Attempts { get; } = [];
    }
    private sealed record HappyResult(string ProfileId, string Remarks, string Domain, string Mode, string DomainStrategy, bool HappyEyeballs, bool PrioritizeIPv6, int Attempts, int Successes, string Status, IReadOnlyList<double> ElapsedMs, double? MedianMs, double? JitterMs);
    private sealed record ProcessSnapshot(IReadOnlyList<ProcessInfo> Processes);
    private sealed record ProcessInfo(int Pid, string Name, string Path, bool Owned);
    private sealed record ResidueSnapshot(IReadOnlyList<int> NewOwnedPids, IReadOnlyList<string> OwnedFiles);
}
