using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler.Builder;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;

namespace ServiceLib.Manager;

public sealed class BypassAutoTestManager
{
	public const int MaxCandidates = 3;

	public static readonly TimeSpan CandidateTimeout = TimeSpan.FromSeconds(15L);

	public static readonly TimeSpan TotalBudget = TimeSpan.FromSeconds(50L);

	private static readonly Lazy<BypassAutoTestManager> _instance = new Lazy<BypassAutoTestManager>(() => new BypassAutoTestManager());

	public static BypassAutoTestManager Instance => _instance.Value;

	private BypassAutoTestManager()
	{
	}

	public static IReadOnlyList<string> BuildCandidateIds(ProfileItem node, IEnumerable<string> selectedProfileIds)
	{
		List<string> list = selectedProfileIds.Where((string x) => !x.IsNullOrEmpty() && x != "builtin:direct:v1").Distinct<string>(StringComparer.Ordinal).ToList();
		if (list.Count > 2)
		{
			throw new InvalidOperationException("Choose up to 2 bypass profiles. Direct is always included.");
		}
		List<string> list2 = new List<string> { "builtin:direct:v1" };
		foreach (string item in list)
		{
			if (BypassProfileManager.IsCompatible(node, item))
			{
				list2.Add(item);
			}
		}
		return list2;
	}

	public async Task<BypassAutoTestRunResult> RunAsync(ProfileItem node, IEnumerable<string> selectedProfileIds, CancellationToken cancellationToken)
	{
		IReadOnlyList<string> candidateIds = BuildCandidateIds(node, selectedProfileIds);
		List<BypassTestResult> results = new List<BypassTestResult>();
		Config config = AppManager.Instance.Config;
		bool wasRunning = CoreManager.Instance.IsRunning;
		string originalPreferred = BypassProfileManager.Instance.GetPreferredProfileId(node.IndexId);
		using CancellationTokenSource totalCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		totalCts.CancelAfter(TotalBudget);
		await CoreManager.Instance.CoreStop();
		try
		{
			foreach (string item in candidateIds)
			{
				cancellationToken.ThrowIfCancellationRequested();
				if (!totalCts.IsCancellationRequested)
				{
					results.Add(await RunCandidateAsync(node, item, totalCts.Token));
					continue;
				}
				break;
			}
		}
		finally
		{
			await CoreManager.Instance.CoreStop();
		}
		bool restored = false;
		string summary = "Testing finished. Preferred bypass was not changed.";
		if (wasRunning && !cancellationToken.IsCancellationRequested)
		{
			try
			{
				CoreConfigContextBuilderAllResult coreConfigContextBuilderAllResult = await CoreConfigContextBuilder.BuildAll(config, node);
				if (coreConfigContextBuilderAllResult.Success)
				{
					await CoreManager.Instance.LoadCore(coreConfigContextBuilderAllResult.MainResult.Context, coreConfigContextBuilderAllResult.PreSocksResult?.Context, originalPreferred);
					restored = CoreManager.Instance.IsRunning;
				}
				summary = (restored ? "Testing finished. Previous connection was restored; preferred bypass was not changed." : "Testing finished. Preferred bypass was not changed, but the previous connection could not be restored.");
			}
			catch (Exception ex)
			{
				Logging.SaveLog("Bypass Auto Test restore", ex);
				summary = "Testing finished. Preferred bypass was not changed, but the previous connection could not be restored.";
			}
		}
		return new BypassAutoTestRunResult(results, restored, summary);
	}

	private static async Task<BypassTestResult> RunCandidateAsync(ProfileItem node, string profileId, CancellationToken totalToken)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		string profileName = BypassProfileManager.GetDisplayName(profileId);
		using CancellationTokenSource candidateCts = CancellationTokenSource.CreateLinkedTokenSource(totalToken);
		candidateCts.CancelAfter(CandidateTimeout);
		BypassTestResult result;
		try
		{
			_ = 2;
			try
			{
				CoreConfigContextBuilderAllResult coreConfigContextBuilderAllResult = await CoreConfigContextBuilder.BuildAll(AppManager.Instance.Config, node);
				if (!coreConfigContextBuilderAllResult.Success)
				{
					result = new BypassTestResult(profileId, profileName, BypassTestStatus.Fail, stopwatch.ElapsedMilliseconds, "Node configuration validation failed.");
				}
				else
				{
					candidateCts.Token.ThrowIfCancellationRequested();
					await CoreManager.Instance.LoadCore(coreConfigContextBuilderAllResult.MainResult.Context, coreConfigContextBuilderAllResult.PreSocksResult?.Context, profileId);
					candidateCts.Token.ThrowIfCancellationRequested();
					result = (CoreManager.Instance.IsRunning ? ((await ProbeUsableEgressAsync(candidateCts.Token)) ? new BypassTestResult(profileId, profileName, BypassTestStatus.Pass, stopwatch.ElapsedMilliseconds, "HTTPS egress succeeded through local SOCKS.") : new BypassTestResult(profileId, profileName, BypassTestStatus.Fail, stopwatch.ElapsedMilliseconds, "HTTPS egress returned an unusable response.")) : new BypassTestResult(profileId, profileName, BypassTestStatus.Fail, stopwatch.ElapsedMilliseconds, "Core did not reach running state."));
				}
			}
			catch (OperationCanceledException) when (!totalToken.IsCancellationRequested)
			{
				result = new BypassTestResult(profileId, profileName, BypassTestStatus.Timeout, stopwatch.ElapsedMilliseconds, "Candidate exceeded 15 second budget.");
			}
			catch (OperationCanceledException)
			{
				result = new BypassTestResult(profileId, profileName, BypassTestStatus.Timeout, stopwatch.ElapsedMilliseconds, "Total test budget reached.");
			}
			catch (Exception ex3)
			{
				Logging.SaveLog("Bypass Auto Test profile=" + profileId, ex3);
				result = new BypassTestResult(profileId, profileName, BypassTestStatus.Fail, stopwatch.ElapsedMilliseconds, "Test failed (" + ex3.GetType().Name + ").");
			}
		}
		finally
		{
			await CoreManager.Instance.CoreStop();
		}
		return result;
	}

	internal static async Task<bool> ProbeUsableEgressAsync(CancellationToken cancellationToken)
	{
		int localPort = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
		HttpClientHandler httpClientHandler = new HttpClientHandler
		{
			Proxy = new WebProxy($"socks5://{"127.0.0.1"}:{localPort}"),
			UseProxy = true,
			AllowAutoRedirect = false
		};
		using (httpClientHandler)
		{
			using HttpClient client = new HttpClient(httpClientHandler)
			{
				Timeout = Timeout.InfiniteTimeSpan
			};
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "https://www.cloudflare.com/cdn-cgi/trace");
			using HttpResponseMessage httpResponseMessage = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
			int statusCode = (int)httpResponseMessage.StatusCode;
			return statusCode >= 200 && statusCode < 300;
		}
	}
}
