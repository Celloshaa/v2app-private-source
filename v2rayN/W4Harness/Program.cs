using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using ServiceLib;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Handler.Fmt;
using ServiceLib.Helper;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Services;

namespace V2App.W4Harness;

internal static class Program
{
    private const int Repetitions = 3;
    private const int QualityConcurrency = 16;
    private const int ThroughputConcurrency = 8;
    private static readonly TimeSpan ProbeDeadline = TimeSpan.FromSeconds(5);
    private const string R1Id = "w2:tcpseg-pos-0-midsld-r1";

    public static async Task<int> Main(string[] args)
    {
        var options = Parse(args);
        if (!AppManager.Instance.InitApp())
        {
            Console.Error.WriteLine("W4HARNESS: InitApp failed.");
            return 2;
        }

        if (options.ApplyDecisions)
        {
            return await ApplyDecisionsAsync(options);
        }

        var activeStateCopy = CopyActiveStateIfRequested(options.ActiveStateSource);
        var processBefore = SnapshotProcesses();
        var plans = new List<VariantPlan>();
        var runtimes = new List<VariantRuntime>();
        var relays = new List<Zapret2FlowRelay>();
        var sessions = new List<Zapret2TestSessionHandle>();

        try
        {
            var profiles = (await AppManager.Instance.ProfileItems(string.Empty) ?? [])
                .Where(IsW4Profile)
                .OrderBy(x => x.Remarks, StringComparer.Ordinal)
                .ToDictionary(x => x.Remarks, StringComparer.Ordinal);

            if (profiles.Count != 5)
            {
                throw new InvalidOperationException($"Expected 5 W4 profiles, found {profiles.Count}.");
            }

            var endpoints = LoadW3Endpoints(options.W3Evidence, profiles.Values);
            var cloudflareEndpoints = await ResolveCloudflareEndpointsAsync(
                AppManager.Instance.Config.SpeedTestItem.CloudflareTunnelTestTargets,
                options.CancellationToken);
            if (cloudflareEndpoints.Count == 0)
            {
                throw new InvalidOperationException("Cloudflare Tunnel targets resolved to no IPv4 endpoint.");
            }

            plans = BuildPlans(profiles, endpoints);
            if (options.ProfileNames.Count > 0)
            {
                plans = plans.Where(x => options.ProfileNames.Contains(x.OriginalNode.Remarks, StringComparer.Ordinal)).ToList();
            }
            if (options.ControlSelected)
            {
                plans = plans.Where(IsSelectedControlPlan).ToList();
            }
            else if (options.Confirm)
            {
                plans = plans.Where(IsConfirmationPlan).ToList();
            }
            foreach (var plan in plans.Where(x => x.PreStatus is null))
            {
                var contaminationNode = JsonUtils.DeepCopy(plan.OriginalNode)
                    ?? throw new InvalidOperationException($"Could not clone {plan.OriginalNode.Remarks} for contamination guard.");
                contaminationNode.Address = plan.UpstreamAddress.ToString();
                if (await Zapret2Manager.ActiveBroadFilterWouldContaminateAsync(contaminationNode))
                {
                    plan.PreStatus = "CONTAMINATED";
                    plan.PreEvidence = $"The user's active broad R4 Zapret filter overlaps the exact selected upstream {plan.UpstreamAddress}:{plan.OriginalNode.Port}. W4/W5 preserved R4 and refused a mixed-attribution measurement.";
                }
            }

            Zapret2OptimizationStrategy controlStrategy;
            if (!string.IsNullOrWhiteSpace(options.ProductPresetId))
            {
                if (!Zapret2ProfileManager.Instance.TryGetProfile(options.ProductPresetId, out var productProfile))
                {
                    throw new InvalidOperationException($"Unknown product Zapret preset: {options.ProductPresetId}");
                }
                controlStrategy = Zapret2OptimizationCatalog.FromProfile(productProfile);
            }
            else
            {
                controlStrategy = Zapret2OptimizationCatalog.BuildTlsForceSpace()
                    .Single(x => string.Equals(x.Id, options.StrategyId, StringComparison.Ordinal));
            }

            var runnable = plans.Where(x => x.PreStatus is null).ToList();
            var connectionCapacity = (Repetitions * (1 + cloudflareEndpoints.Count)) + 8;
            var pending = new List<(VariantPlan Plan, Zapret2FlowRelay Relay, ProfileItem RelayNode, Zapret2PendingTestSession Pending)>();

            foreach (var plan in runnable)
            {
                try
                {
                    var relay = Zapret2FlowRelay.Reserve(plan.UpstreamAddress, plan.OriginalNode.Port, connectionCapacity);
                    relays.Add(relay);
                    var relayNode = Zapret2RelayNodeBuilder.Build(plan.Node, relay.ListenPort);
                    var prepared = Zapret2Manager.Instance.PrepareOptimizationSession(
                        plan.OriginalNode, controlStrategy, plan.UpstreamAddress, relay.SourcePorts);
                    if (prepared.Pending is null)
                    {
                        plan.PreStatus = "ERROR";
                        plan.PreEvidence = prepared.Message;
                        continue;
                    }
                    pending.Add((plan, relay, relayNode, prepared.Pending));
                }
                catch (Exception ex)
                {
                    plan.PreStatus = "ERROR";
                    plan.PreEvidence = $"Preparation error: {ex.GetType().Name}: {ex.Message}";
                }
            }

            var started = new List<(VariantPlan Plan, Zapret2FlowRelay Relay, ProfileItem RelayNode)>();
            foreach (var chunk in pending.Chunk(8))
            {
                var chunkList = chunk.ToList();
                var batch = await Zapret2Manager.Instance.StartOptimizationSessionsAsync(
                    chunkList.Select(x => x.Pending).ToList(),
                    options.CancellationToken);
                if (batch.Sessions.Count == chunkList.Count)
                {
                    sessions.AddRange(batch.Sessions);
                    started.AddRange(chunkList.Select(x => (x.Plan, x.Relay, x.RelayNode)));
                    continue;
                }

                // A demonstrated Windows/Cygwin burst-start failure must not invalidate every
                // independent W4 variant. Re-prepare only the failed chunk and start each
                // session separately so every candidate remains accounted for.
                foreach (var item in chunkList)
                {
                    var retryPrepared = Zapret2Manager.Instance.PrepareOptimizationSession(
                        item.Plan.OriginalNode,
                        controlStrategy,
                        item.Plan.UpstreamAddress,
                        item.Relay.SourcePorts);
                    if (retryPrepared.Pending is null)
                    {
                        item.Plan.PreStatus = "ERROR";
                        item.Plan.PreEvidence = $"Zapret2 re-prepare failed after chunk startup failure: {batch.Message}; {retryPrepared.Message}";
                        continue;
                    }

                    var single = await Zapret2Manager.Instance.StartOptimizationSessionsAsync(
                        [retryPrepared.Pending],
                        options.CancellationToken);
                    if (single.Sessions.Count == 1)
                    {
                        sessions.Add(single.Sessions[0]);
                        started.Add((item.Plan, item.Relay, item.RelayNode));
                    }
                    else
                    {
                        item.Plan.PreStatus = "ERROR";
                        item.Plan.PreEvidence = $"Zapret2 startup failed after chunk fallback: {batch.Message}; {single.Message}";
                    }
                }
            }

            foreach (var item in started)
            {
                item.Relay.Start();
            }

            var localPorts = Zapret2OptimizationManager.AllocateLocalPorts(started.Count);
            var preparedRuntimes = await Task.WhenAll(started.Select((item, index) =>
                PrepareRuntimeAsync(item.Plan, item.RelayNode, localPorts[index], options.CancellationToken)));

            foreach (var preparedRuntime in preparedRuntimes)
            {
                if (preparedRuntime.Runtime is not null)
                {
                    preparedRuntime.Plan!.Runtime = preparedRuntime.Runtime;
                    runtimes.Add(preparedRuntime.Runtime);
                }
                else if (preparedRuntime.Plan is not null)
                {
                    preparedRuntime.Plan.PreStatus = "ERROR";
                    preparedRuntime.Plan.PreEvidence = preparedRuntime.Error;
                }
            }

            await RunQualityRoundsAsync(runtimes, cloudflareEndpoints, options.CancellationToken);
            await RunThroughputWaveAsync(runtimes, options.CancellationToken);

            await StopRuntimesBestEffortAsync(runtimes);
            runtimes.Clear();
            await StopSessionsBestEffortAsync(sessions);
            sessions.Clear();

            foreach (var relay in relays)
            {
                await relay.DisposeAsync();
            }
            relays.Clear();

            await WaitForOwnedProcessesToDrainAsync(TimeSpan.FromSeconds(3));
            var processAfter = SnapshotProcesses();
            var residue = SnapshotResidue(processBefore);

            var resultRows = plans.Select(BuildResult).ToList();
            var report = new
            {
                StartedUtc = options.StartedUtc,
                FinishedUtc = DateTimeOffset.UtcNow,
                Repetitions,
                QualityConcurrency,
                ThroughputConcurrency,
                ZapretStrategy = controlStrategy,
                UpstreamEndpointSource = Path.GetFullPath(options.W3Evidence),
                CloudflareEndpoints = cloudflareEndpoints.Select(x => new
                {
                    x.Host,
                    x.Port,
                    Address = x.Address.ToString()
                }).ToList(),
                CapabilityMatrix = plans.Select(x => new
                {
                    x.Id,
                    Profile = x.OriginalNode.Remarks,
                    x.Dimension,
                    Core = x.CoreType.ToString(),
                    x.RouteOnly,
                    x.EarlyData,
                    x.MuxEnabled,
                    x.XhttpMode,
                    UpstreamAddress = x.UpstreamAddress.ToString(),
                    x.PreStatus,
                    x.PreEvidence
                }).ToList(),
                Results = resultRows,
                ProcessBefore = processBefore,
                ProcessAfter = processAfter,
                Residue = residue,
                Notes = new[]
                {
                    "Each runnable variant uses the selected evidence-backed W2 source-port-owned Zapret control and a fixed W3 r1-ranked IPv4 upstream endpoint for its profile.",
                    "Dimensions are one-factor perturbations around reusable baselines; identical baselines are reused instead of crossed with unrelated dimensions.",
                    "Profile 02 measurements are refused if the user's active R4 broad filter overlaps 95.182.89.248:443; R4 is never stopped for W4.",
                    "Cloudflare RouteOnly probes issue SOCKS CONNECT to exact Cloudflare edge IPs and then TLS with the configured region hostname as SNI.",
                    "Throughput is a bounded 256KiB supporting sample and is not labeled maximum throughput."
                }
            };

            var output = Path.GetFullPath(options.Output);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            await File.WriteAllTextAsync(output, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"W4HARNESS_RESULT {output}");

            return residue.NewOwnedPids.Count == 0 && residue.OwnedFiles.Count == 0 ? 0 : 5;
        }
        finally
        {
            await StopRuntimesBestEffortAsync(runtimes);
            await StopSessionsBestEffortAsync(sessions);
            foreach (var relay in relays)
            {
                try { await relay.DisposeAsync(); } catch { }
            }
            if (activeStateCopy is not null)
            {
                TryDelete(activeStateCopy);
            }
        }
    }

    private static async Task<int> ApplyDecisionsAsync(Options options)
    {
        var config = AppManager.Instance.Config;
        var inbound = config.Inbound.FirstOrDefault()
            ?? throw new InvalidOperationException("W4 optimized state requires a primary inbound.");

        var beforeConfig = new
        {
            inbound.SniffingEnabled,
            inbound.RouteOnly,
            config.TunModeItem.EnableIPv6Address
        };

        inbound.SniffingEnabled = true;
        inbound.RouteOnly = true;
        config.TunModeItem.EnableIPv6Address = false;

        var selected = (await AppManager.Instance.ProfileItems(string.Empty) ?? [])
            .Where(IsW4Profile)
            .OrderBy(x => x.Remarks, StringComparer.Ordinal)
            .ToList();
        if (selected.Count != 5)
        {
            throw new InvalidOperationException($"Expected 5 W4 profiles for optimized state, found {selected.Count}.");
        }

        var earlyData = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["03-cdn-ws-domain"] = 2048,
            ["10-true-fronting-ws"] = 2048,
            ["11-cdn-ws-v6-origin"] = 2560
        };

        var beforeProfiles = selected.Select(SnapshotProfile).ToList();
        foreach (var profile in selected)
        {
            profile.CoreType = ECoreType.Xray;
            profile.MuxEnabled = false;

            if (earlyData.TryGetValue(profile.Remarks, out var size))
            {
                if (profile.GetNetwork() != nameof(ETransport.ws))
                {
                    throw new InvalidOperationException($"{profile.Remarks} is no longer a WebSocket profile.");
                }

                var transport = profile.GetTransportExtra();
                profile.SetTransportExtra(transport with
                {
                    Path = SetEarlyDataParameter(transport.Path ?? string.Empty, size)
                });
            }

            if (profile.Remarks == "04-cdn-xhttp-domain")
            {
                var transport = profile.GetTransportExtra();
                // Across the full + confirmation runs, the existing empty/default XHTTP mode
                // had the best aggregate reliability. Preserve it rather than pinning a weaker
                // explicit mode.
                profile.SetTransportExtra(transport with { XhttpMode = null });
            }
        }

        var updated = await SQLiteHelper.Instance.UpdateAllAsync(selected);
        if (updated != selected.Count)
        {
            throw new InvalidOperationException($"W4 optimized profile update wrote {updated}/{selected.Count} rows.");
        }
        if (await ConfigHandler.SaveConfig(config) != 0)
        {
            throw new InvalidOperationException("W4 optimized config save failed.");
        }

        var reloadedProfileItems = (await AppManager.Instance.ProfileItems(string.Empty) ?? [])
            .Where(IsW4Profile)
            .OrderBy(x => x.Remarks, StringComparer.Ordinal)
            .ToList();
        var reloadedProfiles = reloadedProfileItems.Select(SnapshotProfile).ToList();

        var defaultsPath = Path.Combine(AppContext.BaseDirectory, "defaults", "default-imports.txt");
        var defaultsUpdated = 0;
        if (File.Exists(defaultsPath))
        {
            var optimizedByRemark = reloadedProfileItems.ToDictionary(x => x.Remarks, StringComparer.Ordinal);
            var lines = await File.ReadAllLinesAsync(defaultsPath);
            for (var i = 0; i < lines.Length; i++)
            {
                var parsed = FmtHandler.ResolveConfig(lines[i], out _);
                if (parsed is null || !optimizedByRemark.TryGetValue(parsed.Remarks, out var optimized))
                {
                    continue;
                }

                var uri = FmtHandler.GetShareUri(optimized);
                if (uri.IsNullOrEmpty())
                {
                    throw new InvalidOperationException($"Could not serialize optimized default {optimized.Remarks}.");
                }
                lines[i] = uri!;
                defaultsUpdated++;
            }
            await File.WriteAllLinesAsync(defaultsPath, lines);
        }

        var report = new
        {
            AppliedUtc = DateTimeOffset.UtcNow,
            Scope = "W4 sidecar only; the open R4 package is not modified.",
            BeforeConfig = beforeConfig,
            AfterConfig = new
            {
                inbound.SniffingEnabled,
                inbound.RouteOnly,
                config.TunModeItem.EnableIPv6Address
            },
            BeforeProfiles = beforeProfiles,
            AfterProfiles = reloadedProfiles,
            DefaultsPath = defaultsPath,
            DefaultsUpdated = defaultsUpdated,
            Decisions = new[]
            {
                "RouteOnly=true with sniffing preserved; IPv6 interface=false for the current access path.",
                "Profiles 03/10 use Xray WebSocket Early Data 2048; profile 11 uses 2560.",
                "All five W4 profiles stay on Xray and profile mux stays disabled.",
                "Profile 04 keeps the existing/default XHTTP mode.",
                "Profile 02 keeps its existing REALITY/Vision transport; only core/mux baseline is preserved."
            }
        };

        var output = Path.GetFullPath(options.Output);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        await File.WriteAllTextAsync(output, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"W4HARNESS_APPLY_RESULT {output}");
        return 0;
    }

    private static object SnapshotProfile(ProfileItem profile)
    {
        var transport = profile.GetTransportExtra();
        return new
        {
            profile.IndexId,
            profile.Remarks,
            CoreType = profile.CoreType?.ToString(),
            profile.MuxEnabled,
            Network = profile.GetNetwork(),
            transport.Path,
            transport.Host,
            transport.XhttpMode,
            Flow = profile.GetProtocolExtra().Flow,
            profile.StreamSecurity
        };
    }

    private static string SetEarlyDataParameter(string path, int size)
    {
        var parts = path.Split('?', 2);
        var basePath = parts[0];
        var query = parts.Length == 2
            ? parts[1].Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Where(x => !x.StartsWith("ed=", StringComparison.OrdinalIgnoreCase))
                .ToList()
            : [];
        query.Add($"ed={size}");
        return query.Count == 0 ? basePath : $"{basePath}?{string.Join("&", query)}";
    }

    private static bool IsW4Profile(ProfileItem node)
        => node.Remarks is "02-direct-domain-reality"
            or "03-cdn-ws-domain"
            or "04-cdn-xhttp-domain"
            or "10-true-fronting-ws"
            or "11-cdn-ws-v6-origin";

    private static IReadOnlyDictionary<string, IPAddress> LoadW3Endpoints(
        string path,
        IEnumerable<ProfileItem> profiles)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(path)));
        var result = new Dictionary<string, IPAddress>(StringComparer.Ordinal);

        var byId = profiles.ToDictionary(x => x.IndexId, StringComparer.Ordinal);
        var best = new Dictionary<string, (int Successes, double Median, string Address)>(StringComparer.Ordinal);
        foreach (var item in document.RootElement.GetProperty("ExactZapretControls").EnumerateArray())
        {
            if (!string.Equals(item.GetProperty("Family").GetString(), nameof(AddressFamily.InterNetwork), StringComparison.Ordinal)
                && !string.Equals(item.GetProperty("Family").GetString(), "InterNetwork", StringComparison.Ordinal))
            {
                continue;
            }
            var profileId = item.GetProperty("ProfileId").GetString() ?? string.Empty;
            if (!byId.TryGetValue(profileId, out var profile))
            {
                continue;
            }
            var control = item.GetProperty("Results").EnumerateArray()
                .FirstOrDefault(x => string.Equals(x.GetProperty("StrategyId").GetString(), R1Id, StringComparison.Ordinal));
            if (control.ValueKind == JsonValueKind.Undefined || !control.GetProperty("Supported").GetBoolean())
            {
                continue;
            }
            var successes = control.GetProperty("Successes").GetInt32();
            if (successes == 0)
            {
                continue;
            }
            var median = control.GetProperty("MedianTtfbMs").GetDouble();
            var address = item.GetProperty("Address").GetString() ?? string.Empty;
            if (!best.TryGetValue(profile.Remarks, out var current)
                || successes > current.Successes
                || (successes == current.Successes && median < current.Median))
            {
                best[profile.Remarks] = (successes, median, address);
            }
        }

        foreach (var pair in best)
        {
            result[pair.Key] = IPAddress.Parse(pair.Value.Address);
        }

        var directProfile = profiles.Single(x => x.Remarks == "02-direct-domain-reality");
        var attribution = document.RootElement.GetProperty("ResolverAnswerAttribution")
            .GetProperty(directProfile.Address)
            .EnumerateArray()
            .FirstOrDefault(x => string.Equals(x.GetProperty("Family").GetString(), "InterNetwork", StringComparison.Ordinal));
        if (attribution.ValueKind != JsonValueKind.Undefined)
        {
            result[directProfile.Remarks] = IPAddress.Parse(attribution.GetProperty("Address").GetString()!);
        }

        foreach (var profile in profiles)
        {
            if (!result.ContainsKey(profile.Remarks))
            {
                throw new InvalidOperationException($"W3 did not provide a usable IPv4 endpoint for {profile.Remarks}.");
            }
        }
        return result;
    }

    private static List<VariantPlan> BuildPlans(
        IReadOnlyDictionary<string, ProfileItem> profiles,
        IReadOnlyDictionary<string, IPAddress> endpoints)
    {
        var plans = new List<VariantPlan>();

        var reality = profiles["02-direct-domain-reality"];
        plans.Add(Build(reality, endpoints[reality.Remarks], "routeonly", "xray-routeoff-vision", ECoreType.Xray, false));
        plans.Add(Build(reality, endpoints[reality.Remarks], "routeonly", "xray-routeon-vision", ECoreType.Xray, true));
        plans.Add(Build(reality, endpoints[reality.Remarks], "core", "singbox-vision", ECoreType.sing_box, null));

        foreach (var name in new[] { "03-cdn-ws-domain", "10-true-fronting-ws", "11-cdn-ws-v6-origin" })
        {
            var profile = profiles[name];
            var ip = endpoints[name];

            plans.Add(Build(profile, ip, "routeonly", "xray-routeoff-base", ECoreType.Xray, false));
            plans.Add(Build(profile, ip, "baseline", "xray-routeon-base", ECoreType.Xray, true));
            plans.Add(Build(profile, ip, "core", "singbox-base", ECoreType.sing_box, null));

            plans.Add(Build(profile, ip, "ws-early-data", "xray-ed2048", ECoreType.Xray, true, earlyData: 2048));
            plans.Add(Build(profile, ip, "ws-early-data", "xray-ed2560", ECoreType.Xray, true, earlyData: 2560));
            plans.Add(Build(profile, ip, "ws-early-data", "singbox-ed2048", ECoreType.sing_box, null, earlyData: 2048));
            plans.Add(Build(profile, ip, "ws-early-data", "singbox-ed2560", ECoreType.sing_box, null, earlyData: 2560));

            plans.Add(Build(profile, ip, "mux", "xray-mux-on", ECoreType.Xray, true, muxEnabled: true));
            plans.Add(Build(profile, ip, "mux", "singbox-mux-on", ECoreType.sing_box, null, muxEnabled: true));
        }

        var xhttp = profiles["04-cdn-xhttp-domain"];
        var xhttpIp = endpoints[xhttp.Remarks];
        plans.Add(Build(xhttp, xhttpIp, "routeonly", "xray-routeoff-current", ECoreType.Xray, false));
        plans.Add(Build(xhttp, xhttpIp, "baseline", "xray-routeon-current", ECoreType.Xray, true));
        plans.Add(Build(xhttp, xhttpIp, "xhttp-mode", "xray-xhttp-auto", ECoreType.Xray, true, xhttpMode: "auto"));
        plans.Add(Build(xhttp, xhttpIp, "xhttp-mode", "xray-xhttp-packet-up", ECoreType.Xray, true, xhttpMode: "packet-up"));
        plans.Add(Build(xhttp, xhttpIp, "xhttp-mode", "xray-xhttp-stream-up", ECoreType.Xray, true, xhttpMode: "stream-up"));
        plans.Add(Build(xhttp, xhttpIp, "xhttp-mode", "xray-xhttp-stream-one", ECoreType.Xray, true, xhttpMode: "stream-one"));

        var excluded = Build(xhttp, xhttpIp, "core", "singbox-xhttp", ECoreType.sing_box, null);
        excluded.PreStatus = "UNSUPPORTED";
        excluded.PreEvidence = "Current V2App sing-box generator has no XHTTP outbound transport implementation; this candidate is capability-gated out rather than misreported as a network failure.";
        plans.Add(excluded);

        return plans;
    }

    private static bool IsSelectedControlPlan(VariantPlan plan)
    {
        var suffix = plan.Id[(plan.Id.IndexOf(':') + 1)..];
        return plan.OriginalNode.Remarks switch
        {
            "03-cdn-ws-domain" or "10-true-fronting-ws"
                => suffix is "xray-routeon-base" or "xray-ed2048",
            "11-cdn-ws-v6-origin"
                => suffix is "xray-routeon-base" or "xray-ed2560",
            "04-cdn-xhttp-domain"
                => suffix is "xray-routeoff-current" or "xray-routeon-current",
            _ => false
        };
    }

    private static bool IsConfirmationPlan(VariantPlan plan)
    {
        var suffix = plan.Id[(plan.Id.IndexOf(':') + 1)..];
        return plan.OriginalNode.Remarks switch
        {
            "03-cdn-ws-domain" or "10-true-fronting-ws" or "11-cdn-ws-v6-origin"
                => suffix is "xray-routeoff-base"
                    or "xray-routeon-base"
                    or "singbox-base"
                    or "xray-ed2048"
                    or "xray-ed2560"
                    or "xray-mux-on",
            "04-cdn-xhttp-domain"
                => suffix is "xray-routeoff-current"
                    or "xray-routeon-current"
                    or "xray-xhttp-auto"
                    or "xray-xhttp-packet-up",
            _ => false
        };
    }

    private static VariantPlan Build(
        ProfileItem source,
        IPAddress upstream,
        string dimension,
        string suffix,
        ECoreType coreType,
        bool? routeOnly,
        int? earlyData = null,
        bool muxEnabled = false,
        string? xhttpMode = null)
    {
        var node = JsonUtils.DeepCopy(source)
            ?? throw new InvalidOperationException($"Could not clone {source.Remarks}.");
        node.CoreType = coreType;
        node.MuxEnabled = muxEnabled;

        if (node.GetNetwork() == nameof(ETransport.ws))
        {
            var transport = node.GetTransportExtra();
            var path = RemoveEarlyDataParameter(transport.Path ?? string.Empty);
            if (earlyData.HasValue)
            {
                path = SetEarlyDataParameter(path, earlyData.Value);
            }
            node.SetTransportExtra(transport with { Path = path });
        }
        else if (earlyData.HasValue)
        {
            throw new InvalidOperationException("Early Data variant requires WebSocket.");
        }

        if (xhttpMode is not null)
        {
            var transport = node.GetTransportExtra();
            if (node.GetNetwork() != nameof(ETransport.xhttp))
            {
                throw new InvalidOperationException("XHTTP mode variant requires XHTTP.");
            }
            node.SetTransportExtra(transport with { XhttpMode = xhttpMode });
        }

        return new VariantPlan(
            $"{source.Remarks}:{suffix}",
            dimension,
            source,
            node,
            coreType,
            routeOnly,
            earlyData,
            muxEnabled,
            xhttpMode,
            upstream);
    }

    private static string RemoveEarlyDataParameter(string path)
    {
        var parts = path.Split('?', 2);
        if (parts.Length == 1)
        {
            return path;
        }

        var query = parts[1].Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(x => !x.StartsWith("ed=", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return query.Length == 0 ? parts[0] : $"{parts[0]}?{string.Join("&", query)}";
    }

    private static async Task<PreparedRuntime> PrepareRuntimeAsync(
        VariantPlan plan,
        ProfileItem relayNode,
        int localPort,
        CancellationToken cancellationToken)
    {
        ProcessService? process = null;
        try
        {
            var config = JsonUtils.DeepCopy(AppManager.Instance.Config)
                ?? throw new InvalidOperationException("Could not clone W4 settings.");
            config.TunModeItem.EnableTun = false;

            var inbound = config.Inbound.FirstOrDefault()
                ?? throw new InvalidOperationException("W4 requires a primary inbound.");
            inbound.SniffingEnabled = true;
            inbound.DestOverride = ["http", "tls"];
            if (plan.RouteOnly.HasValue)
            {
                inbound.RouteOnly = plan.RouteOnly.Value;
            }

            process = await CoreManager.Instance.LoadCoreConfigIsolatedTest(config, relayNode, localPort);
            if (process is null or { HasExited: true })
            {
                process?.Dispose();
                return new(plan, null, "Isolated core did not reach running state.");
            }
            if (!await WaitForSocksPortAsync(localPort, cancellationToken))
            {
                await process.StopAsync();
                process.Dispose();
                return new(plan, null, "Isolated SOCKS listener did not become ready.");
            }

            return new(
                plan,
                new VariantRuntime(
                    plan,
                    config,
                    process,
                    localPort,
                    new WebProxy($"socks5://{Global.Loopback}:{localPort}")),
                null);
        }
        catch (Exception ex)
        {
            if (process is not null)
            {
                try { await process.StopAsync(); } catch { }
                process.Dispose();
            }
            return new(plan, null, $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    private static async Task RunQualityRoundsAsync(
        IReadOnlyList<VariantRuntime> runtimes,
        IReadOnlyList<CloudflareEndpoint> cloudflareEndpoints,
        CancellationToken cancellationToken)
    {
        for (var round = 0; round < Repetitions; round++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using (var normalGate = new SemaphoreSlim(Math.Min(QualityConcurrency, Math.Max(1, runtimes.Count))))
            {
                var normal = await Task.WhenAll(runtimes.Select(async runtime =>
                {
                    await normalGate.WaitAsync(cancellationToken);
                    try
                    {
                        var elapsed = await MeasureHttpTtfbAsync(
                            runtime.Proxy,
                            runtime.Config.SpeedTestItem.SpeedPingTestUrl,
                            cancellationToken);
                        return (runtime, elapsed);
                    }
                    finally
                    {
                        normalGate.Release();
                    }
                }));
                foreach (var sample in normal)
                {
                    sample.runtime.NormalSamples.Add(sample.elapsed);
                }
            }

            var allCloudflare = runtimes
                .SelectMany(runtime => cloudflareEndpoints.Select(endpoint => (runtime, endpoint)))
                .ToList();
            using var cloudflareGate = new SemaphoreSlim(Math.Min(QualityConcurrency, Math.Max(1, allCloudflare.Count)));
            var cloudflare = await Task.WhenAll(allCloudflare.Select(async pair =>
            {
                await cloudflareGate.WaitAsync(cancellationToken);
                try
                {
                    var elapsed = await ProbeCloudflareEdgeOnceAsync(
                        pair.runtime.LocalPort,
                        pair.endpoint,
                        cancellationToken);
                    return (pair.runtime, pair.endpoint, elapsed);
                }
                finally
                {
                    cloudflareGate.Release();
                }
            }));

            foreach (var runtime in runtimes)
            {
                var samples = cloudflare.Where(x => ReferenceEquals(x.runtime, runtime)).ToList();
                runtime.CloudflareRounds.Add(new CloudflareRound(
                    round + 1,
                    samples.Count(x => x.elapsed > 0),
                    samples.Count,
                    samples.Where(x => x.elapsed > 0).Select(x => x.elapsed).DefaultIfEmpty(0).Min(),
                    samples.Select(x => new CloudflareEndpointSample(
                        x.endpoint.Host,
                        x.endpoint.Port,
                        x.endpoint.Address.ToString(),
                        x.elapsed)).ToList()));
            }
        }
    }

    private static async Task RunThroughputWaveAsync(
        IReadOnlyList<VariantRuntime> runtimes,
        CancellationToken cancellationToken)
    {
        using var gate = new SemaphoreSlim(Math.Min(ThroughputConcurrency, Math.Max(1, runtimes.Count)));
        await Task.WhenAll(runtimes.Select(async runtime =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                runtime.Throughput = await MeasureShortThroughputAsync(
                    runtime.Proxy,
                    runtime.Config.SpeedTestItem.SpeedTestUrl,
                    runtime.Config.SpeedTestItem.SpeedTestTimeout,
                    cancellationToken);
            }
            finally
            {
                gate.Release();
            }
        }));
    }

    private static async Task<double> MeasureHttpTtfbAsync(
        IWebProxy proxy,
        string? url,
        CancellationToken cancellationToken)
    {
        if (url.IsNullOrEmpty())
        {
            url = Global.SpeedPingTestUrls.First();
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(ProbeDeadline);
        using var handler = new SocketsHttpHandler
        {
            Proxy = proxy,
            UseProxy = true,
            ConnectTimeout = ProbeDeadline
        };
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        var timer = Stopwatch.StartNew();
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            timer.Stop();
            return response.IsSuccessStatusCode ? Math.Max(1, timer.Elapsed.TotalMilliseconds) : 0;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return 0;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or SocketException)
        {
            return 0;
        }
    }

    private static async Task<ThroughputSample> MeasureShortThroughputAsync(
        IWebProxy proxy,
        string? url,
        int configuredTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        if (url.IsNullOrEmpty())
        {
            return new(null, 0, null, "SpeedTestUrl is empty.");
        }

        var timeout = TimeSpan.FromSeconds(Math.Max(10, configuredTimeoutSeconds));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        using var handler = new SocketsHttpHandler
        {
            Proxy = proxy,
            UseProxy = true,
            ConnectTimeout = ProbeDeadline
        };
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, 262143);
        var timer = Stopwatch.StartNew();
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (!response.IsSuccessStatusCode)
            {
                return new((int)response.StatusCode, 0, null, $"HTTP {(int)response.StatusCode}");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
            var buffer = new byte[32768];
            var total = 0;
            while (total < 262144)
            {
                var read = await stream.ReadAsync(
                    buffer.AsMemory(0, Math.Min(buffer.Length, 262144 - total)),
                    deadline.Token);
                if (read == 0)
                {
                    break;
                }
                total += read;
            }
            timer.Stop();

            if (total < 65536)
            {
                return new(
                    (int)response.StatusCode,
                    total,
                    null,
                    $"Insufficient payload for throughput: {total} bytes.");
            }

            double? kibPerSecond = timer.Elapsed.TotalSeconds <= 0
                ? null
                : total / 1024d / timer.Elapsed.TotalSeconds;
            return new((int)response.StatusCode, total, kibPerSecond, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(null, 0, null, "TIMEOUT");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or SocketException)
        {
            return new(null, 0, null, $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    private static async Task<IReadOnlyList<CloudflareEndpoint>> ResolveCloudflareEndpointsAsync(
        string configured,
        CancellationToken cancellationToken)
    {
        var targets = ConnectionLabManager.ParseCloudflareTunnelTargets(configured);
        var endpoints = new List<CloudflareEndpoint>();
        foreach (var target in targets)
        {
            var addresses = await Dns.GetHostAddressesAsync(target.Host).WaitAsync(cancellationToken);
            endpoints.AddRange(addresses
                .Where(x => x.AddressFamily == AddressFamily.InterNetwork)
                .Distinct()
                .Select(x => new CloudflareEndpoint(target.Host, target.Port, x)));
        }
        return endpoints
            .GroupBy(x => $"{x.Host}|{x.Port}|{x.Address}", StringComparer.OrdinalIgnoreCase)
            .Select(x => x.First())
            .OrderBy(x => x.Host, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Address.ToString(), StringComparer.Ordinal)
            .ToList();
    }

    private static async Task<int> ProbeCloudflareEdgeOnceAsync(
        int socksPort,
        CloudflareEndpoint endpoint,
        CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(ProbeDeadline);
        var timer = Stopwatch.StartNew();
        try
        {
            using var tcp = new TcpClient(AddressFamily.InterNetwork);
            await tcp.ConnectAsync(IPAddress.Loopback, socksPort, deadline.Token);
            using var stream = tcp.GetStream();

            await stream.WriteAsync(new byte[] { 0x05, 0x01, 0x00 }, deadline.Token);
            var greeting = new byte[2];
            await ReadExactAsync(stream, greeting, deadline.Token);
            if (greeting[0] != 0x05 || greeting[1] != 0x00)
            {
                return 0;
            }

            var addressBytes = endpoint.Address.GetAddressBytes();
            var request = new byte[4 + addressBytes.Length + 2];
            request[0] = 0x05;
            request[1] = 0x01;
            request[2] = 0x00;
            request[3] = 0x01;
            Buffer.BlockCopy(addressBytes, 0, request, 4, addressBytes.Length);
            request[^2] = (byte)(endpoint.Port >> 8);
            request[^1] = (byte)(endpoint.Port & 0xff);
            await stream.WriteAsync(request, deadline.Token);
            if (!await ReadSocksConnectReplyAsync(stream, deadline.Token))
            {
                return 0;
            }

            var expectedCertificate = false;
            using var tls = new SslStream(stream, false, (_, certificate, _, _) =>
            {
                if (certificate is null)
                {
                    return false;
                }

                using var cert = X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
                var now = DateTime.UtcNow;
                expectedCertificate =
                    cert.Subject.Contains("CloudFlare Origin Certificate", StringComparison.OrdinalIgnoreCase)
                    && cert.Issuer.Contains("CloudFlare Origin SSL", StringComparison.OrdinalIgnoreCase)
                    && cert.NotBefore.ToUniversalTime() <= now
                    && cert.NotAfter.ToUniversalTime() >= now;
                return expectedCertificate;
            });

            try
            {
                await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
                {
                    TargetHost = endpoint.Host,
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck
                }, deadline.Token);
            }
            catch (AuthenticationException) when (expectedCertificate)
            {
            }

            return expectedCertificate ? (int)Math.Max(1, timer.ElapsedMilliseconds) : 0;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return 0;
        }
        catch (Exception ex) when (ex is IOException or SocketException or AuthenticationException)
        {
            return 0;
        }
    }

    private static async Task<bool> ReadSocksConnectReplyAsync(
        NetworkStream stream,
        CancellationToken cancellationToken)
    {
        var header = new byte[4];
        await ReadExactAsync(stream, header, cancellationToken);
        if (header[0] != 0x05 || header[1] != 0x00)
        {
            return false;
        }

        var addressLength = header[3] switch
        {
            0x01 => 4,
            0x04 => 16,
            0x03 => -1,
            _ => 0
        };
        if (addressLength == 0)
        {
            return false;
        }
        if (addressLength < 0)
        {
            var len = new byte[1];
            await ReadExactAsync(stream, len, cancellationToken);
            addressLength = len[0];
        }

        var tail = new byte[addressLength + 2];
        await ReadExactAsync(stream, tail, cancellationToken);
        return true;
    }

    private static async Task ReadExactAsync(
        Stream stream,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
    {
        var read = 0;
        while (read < buffer.Length)
        {
            var count = await stream.ReadAsync(buffer[read..], cancellationToken);
            if (count == 0)
            {
                throw new IOException("Unexpected EOF.");
            }
            read += count;
        }
    }

    private static async Task<bool> WaitForSocksPortAsync(int port, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(ProbeDeadline);
        while (!deadline.IsCancellationRequested)
        {
            try
            {
                using var tcp = new TcpClient();
                using var attempt = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
                attempt.CancelAfter(TimeSpan.FromMilliseconds(100));
                await tcp.ConnectAsync(IPAddress.Loopback, port, attempt.Token);
                return true;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
            }
            catch (SocketException)
            {
            }
            await Task.Delay(25, CancellationToken.None);
        }
        cancellationToken.ThrowIfCancellationRequested();
        return false;
    }

    private static W4Result BuildResult(VariantPlan plan)
    {
        var runtime = plan.Runtime;
        if (runtime is null)
        {
            return new W4Result(
                plan.Id,
                plan.OriginalNode.Remarks,
                plan.Dimension,
                plan.CoreType.ToString(),
                plan.RouteOnly,
                plan.EarlyData,
                plan.MuxEnabled,
                plan.XhttpMode,
                plan.UpstreamAddress.ToString(),
                plan.PreStatus ?? "ERROR",
                plan.PreEvidence,
                Repetitions,
                0,
                [],
                null,
                null,
                [],
                null);
        }

        var normalSuccess = runtime.NormalSamples.Count(x => x > 0);
        var cfSuccessRounds = runtime.CloudflareRounds.Count(x => x.Successes > 0);
        var status = normalSuccess == Repetitions && cfSuccessRounds == Repetitions
            ? "PASS"
            : normalSuccess > 0 || cfSuccessRounds > 0
                ? "PARTIAL"
                : "FAIL";

        var successfulNormal = runtime.NormalSamples.Where(x => x > 0).ToArray();
        var successfulCf = runtime.CloudflareRounds
            .Where(x => x.FastestMs > 0)
            .Select(x => (double)x.FastestMs)
            .ToArray();

        return new W4Result(
            plan.Id,
            plan.OriginalNode.Remarks,
            plan.Dimension,
            plan.CoreType.ToString(),
            plan.RouteOnly,
            plan.EarlyData,
            plan.MuxEnabled,
            plan.XhttpMode,
            plan.UpstreamAddress.ToString(),
            status,
            null,
            Repetitions,
            normalSuccess,
            runtime.NormalSamples.ToArray(),
            Median(successfulNormal),
            Jitter(successfulNormal),
            runtime.CloudflareRounds.ToArray(),
            runtime.Throughput);
    }

    private static double? Median(double[] values)
    {
        if (values.Length == 0)
        {
            return null;
        }
        Array.Sort(values);
        var middle = values.Length / 2;
        return values.Length % 2 == 0
            ? (values[middle - 1] + values[middle]) / 2d
            : values[middle];
    }

    private static double? Jitter(double[] values)
    {
        if (values.Length == 0)
        {
            return null;
        }
        if (values.Length == 1)
        {
            return 0;
        }
        var average = values.Average();
        return Math.Sqrt(values.Sum(x => Math.Pow(x - average, 2)) / values.Length);
    }

    private static async Task StopRuntimesBestEffortAsync(IReadOnlyList<VariantRuntime> runtimes)
    {
        await Task.WhenAll(runtimes.Select(async runtime =>
        {
            try { await runtime.Process.StopAsync(); } catch { }
            runtime.Process.Dispose();
        }));
    }

    private static async Task StopSessionsBestEffortAsync(IReadOnlyList<Zapret2TestSessionHandle> sessions)
    {
        if (sessions.Count == 0)
        {
            return;
        }
        try
        {
            await Zapret2Manager.Instance.StopOptimizationSessionsAsync(sessions);
        }
        catch
        {
            foreach (var session in sessions)
            {
                try { await Zapret2Manager.Instance.StopOptimizationSessionAsync(session); } catch { }
            }
        }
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
        foreach (var name in new[] { "v2rayN", "xray", "sing-box", "winws2", "v2rayN.Zapret2Helper" })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        var path = process.MainModule?.FileName ?? string.Empty;
                        items.Add(new(
                            process.Id,
                            name,
                            path,
                            path.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)));
                    }
                    catch
                    {
                        items.Add(new(process.Id, name, string.Empty, false));
                    }
                }
            }
        }
        return new(items);
    }

    private static ResidueSnapshot SnapshotResidue(ProcessSnapshot before)
    {
        var baseline = before.Processes.Where(x => x.Owned).Select(x => x.Pid).ToHashSet();
        var after = SnapshotProcesses();
        var newOwned = after.Processes
            .Where(x => x.Owned && !baseline.Contains(x.Pid))
            .Select(x => x.Pid)
            .Order()
            .ToArray();
        var configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "guiConfigs");
        var files = Directory.Exists(configDir)
            ? Directory.GetFiles(configDir, "zapret2-w2-*", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileName)
                .Where(x => x is not null)
                .Order()
                .ToArray()!
            : [];
        return new(newOwned, files);
    }

    private static string? CopyActiveStateIfRequested(string? source)
    {
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
        {
            return null;
        }
        var target = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "guiConfigs", "zapret2-helper-state.json");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(source, target, true);
        return target;
    }

    private static Options Parse(string[] args)
    {
        var output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "evidence", $"w4-live-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
        string? activeState = null;
        string? w3 = null;
        var confirm = false;
        var controlSelected = false;
        var applyDecisions = false;
        var strategyId = R1Id;
        string? productPresetId = null;
        var profileNames = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--output" when i + 1 < args.Length:
                    output = args[++i];
                    break;
                case "--active-state-source" when i + 1 < args.Length:
                    activeState = args[++i];
                    break;
                case "--w3-evidence" when i + 1 < args.Length:
                    w3 = args[++i];
                    break;
                case "--confirm":
                    confirm = true;
                    break;
                case "--control-selected":
                    controlSelected = true;
                    break;
                case "--strategy-id" when i + 1 < args.Length:
                    strategyId = args[++i];
                    break;
                case "--product-preset" when i + 1 < args.Length:
                    productPresetId = args[++i];
                    break;
                case "--profiles" when i + 1 < args.Length:
                    profileNames = args[++i]
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Distinct(StringComparer.Ordinal)
                        .ToList();
                    break;
                case "--apply-decisions":
                    applyDecisions = true;
                    break;
                default:
                    throw new ArgumentException($"Unknown/incomplete argument: {args[i]}");
            }
        }
        if (!applyDecisions && string.IsNullOrWhiteSpace(w3))
        {
            throw new ArgumentException("--w3-evidence is required.");
        }
        return new(output, activeState, w3 ?? string.Empty, confirm, controlSelected, applyDecisions, strategyId, productPresetId, profileNames, DateTimeOffset.UtcNow, CancellationToken.None);
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { }
    }

    private sealed record Options(
        string Output,
        string? ActiveStateSource,
        string W3Evidence,
        bool Confirm,
        bool ControlSelected,
        bool ApplyDecisions,
        string StrategyId,
        string? ProductPresetId,
        IReadOnlyList<string> ProfileNames,
        DateTimeOffset StartedUtc,
        CancellationToken CancellationToken);

    private sealed class VariantPlan(
        string id,
        string dimension,
        ProfileItem originalNode,
        ProfileItem node,
        ECoreType coreType,
        bool? routeOnly,
        int? earlyData,
        bool muxEnabled,
        string? xhttpMode,
        IPAddress upstreamAddress)
    {
        public string Id { get; } = id;
        public string Dimension { get; } = dimension;
        public ProfileItem OriginalNode { get; } = originalNode;
        public ProfileItem Node { get; } = node;
        public ECoreType CoreType { get; } = coreType;
        public bool? RouteOnly { get; } = routeOnly;
        public int? EarlyData { get; } = earlyData;
        public bool MuxEnabled { get; } = muxEnabled;
        public string? XhttpMode { get; } = xhttpMode;
        public IPAddress UpstreamAddress { get; } = upstreamAddress;
        public string? PreStatus { get; set; }
        public string? PreEvidence { get; set; }
        public VariantRuntime? Runtime { get; set; }
    }

    private sealed class VariantRuntime(
        VariantPlan plan,
        Config config,
        ProcessService process,
        int localPort,
        IWebProxy proxy)
    {
        public VariantPlan Plan { get; } = plan;
        public Config Config { get; } = config;
        public ProcessService Process { get; } = process;
        public int LocalPort { get; } = localPort;
        public IWebProxy Proxy { get; } = proxy;
        public List<double> NormalSamples { get; } = [];
        public List<CloudflareRound> CloudflareRounds { get; } = [];
        public ThroughputSample? Throughput { get; set; }
    }

    private sealed record PreparedRuntime(VariantPlan? Plan, VariantRuntime? Runtime, string? Error);

    private sealed record CloudflareEndpoint(string Host, int Port, IPAddress Address);
    private sealed record CloudflareEndpointSample(string Host, int Port, string Address, int ElapsedMs);
    private sealed record CloudflareRound(
        int Round,
        int Successes,
        int Attempts,
        int FastestMs,
        IReadOnlyList<CloudflareEndpointSample> Endpoints);

    private sealed record W4Result(
        string Id,
        string Profile,
        string Dimension,
        string Core,
        bool? RouteOnly,
        int? EarlyData,
        bool MuxEnabled,
        string? XhttpMode,
        string UpstreamAddress,
        string Status,
        string? Evidence,
        int Attempts,
        int NormalSuccesses,
        IReadOnlyList<double> NormalSamples,
        double? NormalMedianMs,
        double? NormalJitterMs,
        IReadOnlyList<CloudflareRound> CloudflareRounds,
        ThroughputSample? Throughput);

    private sealed record ThroughputSample(
        int? StatusCode,
        int Bytes,
        double? KiBPerSecond,
        string? Evidence);

    private sealed record ProcessSnapshot(IReadOnlyList<ProcessInfo> Processes);
    private sealed record ProcessInfo(int Pid, string Name, string Path, bool Owned);
    private sealed record ResidueSnapshot(IReadOnlyList<int> NewOwnedPids, IReadOnlyList<string> OwnedFiles);
}
