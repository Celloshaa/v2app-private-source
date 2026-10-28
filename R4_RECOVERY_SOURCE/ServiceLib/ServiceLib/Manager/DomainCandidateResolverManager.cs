using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Handler.Builder;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;

namespace ServiceLib.Manager;

public sealed class DomainCandidateResolverManager
{
	public const int MaxConsideredCandidates = 8;

	public const int MaxFullVerifications = 3;

	public static readonly TimeSpan CandidateTimeout = TimeSpan.FromSeconds(15L);

	private const string CatalogFileName = "domain-candidates.json";

	private const string CacheFileName = "domain-resolver-cache.json";

	private static readonly Lazy<DomainCandidateResolverManager> _instance = new Lazy<DomainCandidateResolverManager>(() => new DomainCandidateResolverManager());

	private readonly object _sync = new object();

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
		List<DomainResolverTarget> list = new List<DomainResolverTarget>();
		TransportExtraItem transportExtra = node.GetTransportExtra();
		string network = node.GetNetwork();
		string transportClass = GetTransportClass(node);
		if (string.Equals(node.StreamSecurity, "tls", StringComparison.OrdinalIgnoreCase))
		{
			string[] tags = ((node.ConfigType != EConfigType.MASQUE) ? new string[1] { "tls" } : new string[4] { "tls", "masque", "h2", "h3" });
			list.Add(new DomainResolverTarget
			{
				Field = DomainCandidateField.Sni,
				DisplayName = ((node.ConfigType == EConfigType.MASQUE) ? "MASQUE SNI" : "TLS SNI"),
				CurrentValue = (node.Sni ?? string.Empty),
				TransportClass = transportClass,
				Tags = tags
			});
		}
		bool flag;
		switch (network)
		{
		case "ws":
		case "httpupgrade":
		case "xhttp":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag || (network == "raw" && string.Equals(transportExtra.RawHeaderType, "http", StringComparison.OrdinalIgnoreCase)))
		{
			list.Add(new DomainResolverTarget
			{
				Field = DomainCandidateField.Host,
				DisplayName = "Host / authority",
				CurrentValue = (transportExtra.Host ?? string.Empty),
				TransportClass = transportClass,
				Tags = new string[3] { "front-candidate", "tls", "h2" }
			});
		}
		if (network == "grpc")
		{
			list.Add(new DomainResolverTarget
			{
				Field = DomainCandidateField.GrpcAuthority,
				DisplayName = "gRPC authority",
				CurrentValue = (transportExtra.GrpcAuthority ?? string.Empty),
				TransportClass = transportClass,
				Tags = new string[3] { "front-candidate", "h2", "tls" }
			});
		}
		return list;
	}

	public bool CanResolve(ProfileItem node)
	{
		EConfigType configType = node.ConfigType;
		if ((configType == EConfigType.Custom || configType == EConfigType.Outbound || configType == EConfigType.SlipNet) ? true : false)
		{
			return false;
		}
		return GetTargets(node).Count > 0;
	}

	public IReadOnlyList<ConnectionCapabilityItem> GetCapabilitySummary(ProfileItem? node)
	{
		IReadOnlyList<DomainResolverTarget> source;
		if (node != null)
		{
			source = GetTargets(node);
		}
		else
		{
			IReadOnlyList<DomainResolverTarget> readOnlyList = Array.Empty<DomainResolverTarget>();
			source = readOnlyList;
		}
		bool flag = source.Any(delegate(DomainResolverTarget x)
		{
			DomainCandidateField field = x.Field;
			return (uint)(field - 1) <= 1u;
		});
		bool flag2 = node?.StreamSecurity == "reality";
		IPAddress address;
		bool flag3 = node != null && IPAddress.TryParse(node.Address, out address) && address.AddressFamily == AddressFamily.InterNetworkV6;
		return new global::_003C_003Ez__ReadOnlyArray<ConnectionCapabilityItem>(new ConnectionCapabilityItem[6]
		{
			new ConnectionCapabilityItem
			{
				Name = "Direct REALITY",
				Status = (flag2 ? "Active · node-native" : "Node-native"),
				Detail = "REALITY remains a property of the node and is not exposed as a bypass preset."
			},
			new ConnectionCapabilityItem
			{
				Name = "MASQUE",
				Status = ((node != null && node.ConfigType == EConfigType.MASQUE) ? "Active · native core" : "Available · native core"),
				Detail = "The pinned Windows client has native MASQUE config generation. User-supplied credentials/config are required; no private WARP identity is bundled."
			},
			new ConnectionCapabilityItem
			{
				Name = "Explicit MASQUE H2 selector",
				Status = "Unavailable at this pin",
				Detail = "The current Windows profile/core model exposes MASQUE but no explicit H2 transport selector, so P6 does not invent one."
			},
			new ConnectionCapabilityItem
			{
				Name = "Front domain / Host",
				Status = (flag ? "Resolver-supported on this node" : "Configuration-specific"),
				Detail = "Only transports with a real Host/authority field are eligible; it is never a universal bypass toggle."
			},
			new ConnectionCapabilityItem
			{
				Name = "IPv6 origin",
				Status = (flag3 ? "Active · node configuration" : "Configuration-specific"),
				Detail = "IPv6 origin is represented by the node address/configuration, not by a universal bypass profile."
			},
			new ConnectionCapabilityItem
			{
				Name = "Personal REALITY parent tunnel",
				Status = "Not exposed",
				Detail = "No product toggle is shown until a separate bounded live validation proves the chained path."
			}
		});
	}

	public IReadOnlyList<DomainCandidatePlanItem> BuildCandidatePlan(ProfileItem node, DomainResolverTarget target, string? manualCandidate = null)
	{
		EnsureTargetSupported(node, target.Field);
		List<DomainCandidatePlanItem> plan = new List<DomainCandidatePlanItem>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<DomainCandidateCacheEntry> cacheSnapshot = GetCacheSnapshot();
		foreach (DomainCandidateCacheEntry item in from x in cacheSnapshot
			where x.NodeId == node.IndexId && x.TransportClass == target.TransportClass && x.Field == target.Field && x.LastResult == DomainCandidateStatus.Pass
			orderby x.LastVerifiedUtc descending
			select x)
		{
			Add(item.Candidate, "last PASS");
		}
		foreach (DomainCandidateCacheEntry item2 in from x in cacheSnapshot
			where x.TransportClass == target.TransportClass && x.Field == target.Field && x.LastResult == DomainCandidateStatus.Pass
			orderby x.SuccessCount descending, x.LastVerifiedUtc descending
			select x)
		{
			Add(item2.Candidate, "local success");
		}
		Add(target.CurrentValue, "current value");
		if (!manualCandidate.IsNullOrEmpty())
		{
			string text = NormalizeCandidate(manualCandidate);
			if (text == null)
			{
				throw new InvalidDataException("Manual candidate must be a hostname.");
			}
			Add(text, "manual");
		}
		foreach (DomainCandidateCatalogEntry item3 in (from x in LoadCatalog()
			where x.Tags.Count == 0 || x.Tags.Any((string tag) => target.Tags.Contains<string>(tag, StringComparer.OrdinalIgnoreCase))
			orderby x.Priority
			select x).ThenBy<DomainCandidateCatalogEntry, string>((DomainCandidateCatalogEntry x) => x.Domain, StringComparer.OrdinalIgnoreCase))
		{
			Add(item3.Domain, "catalog · " + item3.Source);
		}
		return plan.Take(8).ToList();
		void Add(string? value, string source)
		{
			if (!value.IsNullOrEmpty())
			{
				string text2 = NormalizeCandidate(value);
				if (text2 != null && seen.Add(text2))
				{
					plan.Add(new DomainCandidatePlanItem
					{
						Candidate = text2,
						Source = source
					});
				}
			}
		}
	}

	public ProfileItem CreateCandidateCopy(ProfileItem node, DomainCandidateField field, string candidate)
	{
		EnsureTargetSupported(node, field);
		string text = NormalizeCandidate(candidate) ?? throw new InvalidDataException("Candidate must be a hostname.");
		ProfileItem profileItem = JsonUtils.DeepCopy(node) ?? throw new InvalidDataException("Could not create a temporary node copy.");
		switch (field)
		{
		case DomainCandidateField.Sni:
			profileItem.Sni = text;
			break;
		case DomainCandidateField.Host:
			profileItem.SetTransportExtra(profileItem.GetTransportExtra()with
			{
				Host = text
			});
			break;
		case DomainCandidateField.GrpcAuthority:
			profileItem.SetTransportExtra(profileItem.GetTransportExtra()with
			{
				GrpcAuthority = text
			});
			break;
		default:
			throw new InvalidDataException("Unsupported domain resolver field.");
		}
		return profileItem;
	}

	public async Task<ProfileItem> ApplyCandidateAsync(ProfileItem node, DomainResolverTarget target, DomainCandidateResult result)
	{
		if (result.Status != DomainCandidateStatus.Pass || !result.FullVerified)
		{
			throw new InvalidOperationException("Only a fully verified PASS result can be applied.");
		}
		EnsureTargetSupported(node, target.Field);
		ProfileItem profileItem = CreateCandidateCopy(node, target.Field, result.Candidate);
		if (await ConfigHandler.AddServer(AppManager.Instance.Config, profileItem) != 0)
		{
			throw new InvalidOperationException("The selected domain could not be applied to the node.");
		}
		return (await AppManager.Instance.GetProfileItem(node.IndexId)) ?? throw new InvalidOperationException("The updated node could not be reloaded.");
	}

	public async Task<DomainResolverRunResult> RunAsync(ProfileItem node, DomainResolverTarget target, string? manualCandidate, CancellationToken cancellationToken)
	{
		EnsureTargetSupported(node, target.Field);
		IReadOnlyList<DomainCandidatePlanItem> plan = BuildCandidatePlan(node, target, manualCandidate);
		List<DomainCandidateResult> results = new List<DomainCandidateResult>();
		Config config = AppManager.Instance.Config;
		bool wasRunning = CoreManager.Instance.IsRunning;
		string originalPreferred = BypassProfileManager.Instance.GetPreferredProfileId(node.IndexId);
		int fullVerificationCount = 0;
		bool cancelled = false;
		await CoreManager.Instance.CoreStop();
		try
		{
			int num;
			_ = num - 1;
			_ = 1;
			try
			{
				foreach (DomainCandidatePlanItem planItem in plan)
				{
					cancellationToken.ThrowIfCancellationRequested();
					ProfileItem testNode = CreateCandidateCopy(node, target.Field, planItem.Candidate);
					if (!(await CoreConfigContextBuilder.BuildAll(config, testNode)).Success)
					{
						results.Add(new DomainCandidateResult
						{
							Candidate = planItem.Candidate,
							Source = planItem.Source,
							Status = DomainCandidateStatus.Fail,
							Evidence = "Actual node configuration rejected this field override before launch.",
							FullVerified = false
						});
					}
					else if (fullVerificationCount >= 3)
					{
						results.Add(new DomainCandidateResult
						{
							Candidate = planItem.Candidate,
							Source = planItem.Source,
							Status = DomainCandidateStatus.NotVerified,
							Evidence = "Full verification budget reached.",
							FullVerified = false
						});
					}
					else
					{
						fullVerificationCount = checked(fullVerificationCount + 1);
						DomainCandidateResult domainCandidateResult = await VerifyCandidateAsync(testNode, target, planItem, originalPreferred, cancellationToken);
						results.Add(domainCandidateResult);
						RecordCache(node, target, domainCandidateResult);
					}
				}
			}
			catch (OperationCanceledException)
			{
				cancelled = true;
			}
		}
		finally
		{
			await CoreManager.Instance.CoreStop();
		}
		bool restored = false;
		if (wasRunning)
		{
			try
			{
				CoreConfigContextBuilderAllResult coreConfigContextBuilderAllResult = await CoreConfigContextBuilder.BuildAll(config, node);
				if (coreConfigContextBuilderAllResult.Success)
				{
					await CoreManager.Instance.LoadCore(coreConfigContextBuilderAllResult.MainResult.Context, coreConfigContextBuilderAllResult.PreSocksResult?.Context, originalPreferred);
					restored = CoreManager.Instance.IsRunning;
				}
			}
			catch (Exception ex2)
			{
				Logging.SaveLog("Domain Resolver restore", ex2);
			}
		}
		string text = (cancelled ? "Domain test cancelled. Original node was not changed." : (results.Any((DomainCandidateResult x) => x.Status == DomainCandidateStatus.Pass) ? "Testing finished. Select a PASS result and choose Use to change the node." : "No working domain found in the bounded candidate set."));
		if (wasRunning)
		{
			text += (restored ? " Previous connection was restored." : " Previous connection could not be restored.");
		}
		return new DomainResolverRunResult(results, plan.Count, fullVerificationCount, restored, text);
	}

	private static async Task<DomainCandidateResult> VerifyCandidateAsync(ProfileItem testNode, DomainResolverTarget target, DomainCandidatePlanItem planItem, string bypassProfileId, CancellationToken cancellationToken)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		using (CancellationTokenSource candidateCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
		{
			candidateCts.CancelAfter(CandidateTimeout);
			DomainCandidateResult result;
			try
			{
				_ = 2;
				try
				{
					CoreConfigContextBuilderAllResult coreConfigContextBuilderAllResult = await CoreConfigContextBuilder.BuildAll(AppManager.Instance.Config, testNode);
					if (!coreConfigContextBuilderAllResult.Success)
					{
						result = Failure("Node configuration validation failed.", fullVerified: false);
					}
					else
					{
						candidateCts.Token.ThrowIfCancellationRequested();
						await CoreManager.Instance.LoadCore(coreConfigContextBuilderAllResult.MainResult.Context, coreConfigContextBuilderAllResult.PreSocksResult?.Context, bypassProfileId);
						candidateCts.Token.ThrowIfCancellationRequested();
						if (!CoreManager.Instance.IsRunning)
						{
							result = Failure("Core did not reach running state.", fullVerified: true);
						}
						else
						{
							bool flag = await BypassAutoTestManager.ProbeUsableEgressAsync(candidateCts.Token);
							result = new DomainCandidateResult
							{
								Candidate = planItem.Candidate,
								Source = planItem.Source,
								Status = ((!flag) ? DomainCandidateStatus.Fail : DomainCandidateStatus.Pass),
								ElapsedMs = stopwatch.ElapsedMilliseconds,
								Evidence = (flag ? "HTTPS egress succeeded through the actual tunnel." : "HTTPS egress returned an unusable response."),
								FullVerified = true
							};
						}
					}
				}
				catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
				{
					throw;
				}
				catch (OperationCanceledException)
				{
					result = new DomainCandidateResult
					{
						Candidate = planItem.Candidate,
						Source = planItem.Source,
						Status = DomainCandidateStatus.Timeout,
						ElapsedMs = stopwatch.ElapsedMilliseconds,
						Evidence = "Candidate exceeded the 15 second full-verification budget.",
						FullVerified = true
					};
				}
				catch (Exception ex3)
				{
					Logging.SaveLog($"Domain Resolver field={target.Field}", ex3);
					result = Failure("Tunnel verification failed (" + ex3.GetType().Name + ").", fullVerified: true);
				}
			}
			finally
			{
				await CoreManager.Instance.CoreStop();
			}
			return result;
		}
		DomainCandidateResult Failure(string evidence, bool fullVerified)
		{
			return new DomainCandidateResult
			{
				Candidate = planItem.Candidate,
				Source = planItem.Source,
				Status = DomainCandidateStatus.Fail,
				ElapsedMs = stopwatch.ElapsedMilliseconds,
				Evidence = evidence,
				FullVerified = fullVerified
			};
		}
	}

	private void RecordCache(ProfileItem node, DomainResolverTarget target, DomainCandidateResult result)
	{
		if (!result.FullVerified || result.Status == DomainCandidateStatus.NotVerified)
		{
			return;
		}
		checked
		{
			lock (_sync)
			{
				EnsureCacheLoaded();
				DomainCandidateCacheEntry domainCandidateCacheEntry = _cache.FirstOrDefault((DomainCandidateCacheEntry x) => x.NodeId == node.IndexId && x.TransportClass == target.TransportClass && x.Field == target.Field && string.Equals(x.Candidate, result.Candidate, StringComparison.OrdinalIgnoreCase));
				if (domainCandidateCacheEntry == null)
				{
					domainCandidateCacheEntry = new DomainCandidateCacheEntry
					{
						NodeId = node.IndexId,
						TransportClass = target.TransportClass,
						Field = target.Field,
						Candidate = result.Candidate
					};
					_cache.Add(domainCandidateCacheEntry);
				}
				domainCandidateCacheEntry.LastResult = result.Status;
				domainCandidateCacheEntry.LastVerifiedUtc = DateTime.UtcNow;
				if (result.Status == DomainCandidateStatus.Pass)
				{
					domainCandidateCacheEntry.SuccessCount++;
				}
				SaveCache();
			}
		}
	}

	private IReadOnlyList<DomainCandidateCatalogEntry> LoadCatalog()
	{
		string path = _catalogPath ?? Utils.GetBaseDirectory("domain-candidates.json");
		if (!File.Exists(path))
		{
			return Array.Empty<DomainCandidateCatalogEntry>();
		}
		try
		{
			DomainCandidateCatalog domainCandidateCatalog = JsonSerializer.Deserialize<DomainCandidateCatalog>(File.ReadAllText(path), new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			});
			if (domainCandidateCatalog?.Schema != "v2app.domain-candidates/v1")
			{
				return Array.Empty<DomainCandidateCatalogEntry>();
			}
			return domainCandidateCatalog.Candidates.Where((DomainCandidateCatalogEntry x) => NormalizeCandidate(x.Domain) != null).ToList();
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Domain Resolver catalog load", ex);
			return Array.Empty<DomainCandidateCatalogEntry>();
		}
	}

	private List<DomainCandidateCacheEntry> GetCacheSnapshot()
	{
		lock (_sync)
		{
			EnsureCacheLoaded();
			return (from x in _cache.Select(JsonUtils.DeepCopy)
				where x != null
				select (x)).ToList();
		}
	}

	private void EnsureCacheLoaded()
	{
		if (_cache != null)
		{
			return;
		}
		string path = _cachePath ?? Utils.GetConfigPath("domain-resolver-cache.json");
		if (!File.Exists(path))
		{
			_cache = new List<DomainCandidateCacheEntry>();
			return;
		}
		try
		{
			_cache = JsonSerializer.Deserialize<List<DomainCandidateCacheEntry>>(File.ReadAllText(path), new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			}) ?? new List<DomainCandidateCacheEntry>();
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Domain Resolver cache load", ex);
			_cache = new List<DomainCandidateCacheEntry>();
		}
	}

	private void SaveCache()
	{
		string? path = _cachePath ?? Utils.GetConfigPath("domain-resolver-cache.json");
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		File.WriteAllText(path, JsonSerializer.Serialize(_cache, new JsonSerializerOptions
		{
			WriteIndented = true
		}));
	}

	private void EnsureTargetSupported(ProfileItem node, DomainCandidateField field)
	{
		if (!GetTargets(node).Any((DomainResolverTarget x) => x.Field == field))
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
		string text = candidate.Trim().TrimEnd('.');
		if (text.Length == 0 || text.Contains("://", StringComparison.Ordinal) || text.Contains('/') || text.Contains(' ') || Uri.CheckHostName(text) != UriHostNameType.Dns)
		{
			return null;
		}
		return text.ToLowerInvariant();
	}
}
