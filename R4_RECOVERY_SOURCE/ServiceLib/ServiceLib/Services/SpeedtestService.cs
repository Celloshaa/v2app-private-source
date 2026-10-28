using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;
using ServiceLib.UdpTest;

namespace ServiceLib.Services;

public class SpeedtestService(Config config, Func<SpeedTestResult, Task> updateFunc)
{
	private static readonly string _tag = "SpeedtestService";

	private readonly Config? _config = config;

	private readonly Func<SpeedTestResult, Task>? _updateFunc = updateFunc;

	private readonly Lock _runLock = new Lock();

	private readonly List<CancellationTokenSource> _runCtsList = new List<CancellationTokenSource>();

	private readonly int _speedTestPageSize = config.SpeedTestItem.SpeedTestPageSize ?? 1000;

	private readonly TimeSpan _delayInterval = TimeSpan.FromSeconds(config.SpeedTestItem.SpeedTestDelayInterval ?? 1);

	public Task RunLoop(ESpeedActionType actionType, List<ProfileItem> selecteds, CancellationToken ct = default(CancellationToken))
	{
		CancellationTokenSource cancellationTokenSource;
		using (_runLock.EnterScope())
		{
			cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct);
			_runCtsList.Add(cancellationTokenSource);
		}
		return RunLoopAsync(actionType, selecteds, cancellationTokenSource);
	}

	public void ExitLoop()
	{
		int num = 0;
		List<CancellationTokenSource> list;
		using (_runLock.EnterScope())
		{
			list = _runCtsList.ToList();
			num = list.Count;
		}
		foreach (CancellationTokenSource item in list)
		{
			try
			{
				item.Cancel();
			}
			catch (ObjectDisposedException)
			{
			}
		}
		if (num > 0)
		{
			UpdateFunc("", ResUI.SpeedtestingStop);
		}
	}

	private async Task RunLoopAsync(ESpeedActionType actionType, List<ProfileItem> selecteds, CancellationTokenSource runCts)
	{
		try
		{
			await RunAsync(actionType, selecteds, runCts.Token);
		}
		catch (OperationCanceledException) when (runCts.IsCancellationRequested)
		{
		}
		finally
		{
			try
			{
				await ProfileExManager.Instance.SaveTo();
			}
			finally
			{
				await UpdateFunc("", ResUI.SpeedtestingCompleted);
			}
			using (_runLock.EnterScope())
			{
				_runCtsList.Remove(runCts);
			}
			runCts.Dispose();
		}
	}

	private async Task RunAsync(ESpeedActionType actionType, List<ProfileItem> selecteds, CancellationToken ct = default(CancellationToken))
	{
		List<ServerTestItem> lstSelected = await GetClearItem(actionType, selecteds);
		ConcurrentDictionary<string, byte> completedIds = new ConcurrentDictionary<string, byte>();
		try
		{
			switch (actionType)
			{
			case ESpeedActionType.Tcping:
				await RunTcpingAsync(lstSelected, completedIds, ct);
				break;
			case ESpeedActionType.Realping:
				await RunRealPingBatchAsync(lstSelected, completedIds, 0, ct);
				break;
			case ESpeedActionType.UdpTest:
				await RunUdpTestBatchAsync(lstSelected, completedIds, 0, ct);
				break;
			case ESpeedActionType.Speedtest:
				await RunMixedTestAsync(lstSelected, completedIds, 1, blSpeedTest: true, ct);
				break;
			case ESpeedActionType.Mixedtest:
				await RunMixedTestAsync(lstSelected, completedIds, config.SpeedTestItem.MixedConcurrencyCount, blSpeedTest: true, ct);
				break;
			}
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			UpdateFunc("", ResUI.SpeedtestingStop);
			await SetTestResultAsync(lstSelected.Where((ServerTestItem it) => !completedIds.ContainsKey(it.IndexId)).ToList(), actionType, ResUI.SpeedtestingSkip).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			UpdateFunc("", ex2.Message);
		}
	}

	private async Task<List<ServerTestItem>> GetClearItem(ESpeedActionType actionType, List<ProfileItem> selecteds)
	{
		List<ServerTestItem> lstSelected = new List<ServerTestItem>(selecteds.Count);
		List<string> indexIds = (from it in selecteds
			where !it.IndexId.IsNullOrEmpty() && it.ConfigType != EConfigType.Custom && (it.ConfigType.IsComplexType() || it.Port > 0)
			select it.IndexId).ToList();
		Dictionary<string, ProfileItem> dictionary = await AppManager.Instance.GetProfileItemsByIndexIdsAsMap(indexIds);
		for (int num = 0; num < selecteds.Count; num = checked(num + 1))
		{
			ProfileItem profileItem = selecteds[num];
			if (profileItem.ConfigType != EConfigType.Custom && (profileItem.ConfigType.IsComplexType() || profileItem.Port > 0))
			{
				ProfileItem valueOrDefault = dictionary.GetValueOrDefault(profileItem.IndexId, profileItem);
				lstSelected.Add(new ServerTestItem
				{
					IndexId = profileItem.IndexId,
					Address = profileItem.Address,
					Port = profileItem.Port,
					ConfigType = profileItem.ConfigType,
					QueueNum = num,
					Profile = valueOrDefault,
					CoreType = AppManager.Instance.GetCoreType(valueOrDefault, profileItem.ConfigType)
				});
			}
		}
		await SetTestResultAsync(lstSelected, actionType, ResUI.Speedtesting).ConfigureAwait(continueOnCapturedContext: false);
		if (lstSelected.Count > 1 && (actionType == ESpeedActionType.Speedtest || actionType == ESpeedActionType.Mixedtest))
		{
			NoticeManager.Instance.Enqueue(ResUI.SpeedtestingPressEscToExit);
		}
		return lstSelected;
	}

	private async Task SetTestResultAsync(List<ServerTestItem> lstSelected, ESpeedActionType actionType, string message)
	{
		foreach (ServerTestItem item in lstSelected)
		{
			switch (actionType)
			{
			case ESpeedActionType.Tcping:
			case ESpeedActionType.Realping:
			case ESpeedActionType.UdpTest:
				await UpdateFunc(item.IndexId, message);
				break;
			case ESpeedActionType.Speedtest:
				await UpdateFunc(item.IndexId, "", message);
				break;
			case ESpeedActionType.Mixedtest:
				await UpdateFunc(item.IndexId, message, message);
				break;
			}
		}
	}

	private async Task RunTcpingAsync(List<ServerTestItem> selecteds, ConcurrentDictionary<string, byte> completedIds, CancellationToken ct = default(CancellationToken))
	{
		int pageSize = Math.Min(selecteds.Count, _speedTestPageSize);
		List<List<ServerTestItem>> testBatchItem = GetTestBatchItem(selecteds, pageSize);
		foreach (List<ServerTestItem> item in testBatchItem)
		{
			ct.ThrowIfCancellationRequested();
			ParallelOptions parallelOptions = new ParallelOptions
			{
				MaxDegreeOfParallelism = item.Count,
				CancellationToken = ct
			};
			await Parallel.ForEachAsync(item, parallelOptions, async delegate(ServerTestItem item, CancellationToken innerCt)
			{
				_ = 1;
				try
				{
					int delay = await GetTcpingTime(item.Address, item.Port, innerCt);
					ProfileExManager.Instance.SetTestDelay(item.IndexId, delay);
					await UpdateFunc(item.IndexId, delay.ToString());
					completedIds.TryAdd(item.IndexId, 0);
				}
				catch (OperationCanceledException) when (ct.IsCancellationRequested)
				{
					throw;
				}
				catch (Exception ex2)
				{
					Logging.SaveLog(_tag, ex2);
				}
			});
			await Task.Delay(_delayInterval, ct);
		}
	}

	private async Task RunRealPingBatchAsync(List<ServerTestItem> lstSelected, ConcurrentDictionary<string, byte> completedIds, int pageSize = 0, CancellationToken ct = default(CancellationToken))
	{
		if (pageSize <= 0)
		{
			pageSize = Math.Min(lstSelected.Count, _speedTestPageSize);
		}
		List<List<ServerTestItem>> testBatchItem = GetTestBatchItem(lstSelected, pageSize);
		List<ServerTestItem> lstFailed = new List<ServerTestItem>();
		foreach (List<ServerTestItem> lst in testBatchItem)
		{
			if (!(await RunRealPingAsync(lst, completedIds, ct)))
			{
				lstFailed.AddRange(lst);
			}
			await Task.Delay(_delayInterval, ct);
		}
		int pageSizeNext = pageSize / 2;
		if (lstFailed.Count > 0 && pageSizeNext > 0)
		{
			ct.ThrowIfCancellationRequested();
			await UpdateFunc("", string.Format(ResUI.SpeedtestingTestFailedPart, lstFailed.Count));
			if (pageSizeNext > config.SpeedTestItem.MixedConcurrencyCount)
			{
				await RunRealPingBatchAsync(lstFailed, completedIds, pageSizeNext, ct);
			}
			else
			{
				await RunMixedTestAsync(lstSelected, completedIds, config.SpeedTestItem.MixedConcurrencyCount, blSpeedTest: false, ct);
			}
		}
	}

	private async Task<bool> RunRealPingAsync(List<ServerTestItem> selecteds, ConcurrentDictionary<string, byte> completedIds, CancellationToken ct = default(CancellationToken))
	{
		ProcessService processService = null;
		try
		{
			_ = 2;
			try
			{
				processService = await CoreManager.Instance.LoadCoreConfigSpeedtest(selecteds);
				if (processService == null)
				{
					return false;
				}
				await Task.Delay(1000, ct);
				ParallelOptions parallelOptions = new ParallelOptions
				{
					MaxDegreeOfParallelism = selecteds.Count,
					CancellationToken = ct
				};
				await Parallel.ForEachAsync(selecteds, parallelOptions, async delegate(ServerTestItem it, CancellationToken innerCt)
				{
					if (!it.AllowTest)
					{
						await UpdateFunc(it.IndexId, ResUI.SpeedtestingSkip);
						completedIds.TryAdd(it.IndexId, 0);
						return;
					}
					try
					{
						await DoRealPing(it, completedIds, innerCt);
					}
					catch (OperationCanceledException) when (ct.IsCancellationRequested)
					{
						throw;
					}
					catch (Exception ex4)
					{
						Logging.SaveLog(_tag, ex4);
					}
				});
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex2)
			{
				Logging.SaveLog(_tag, ex2);
			}
		}
		finally
		{
			if (processService != null)
			{
				await (processService?.StopAsync());
			}
		}
		return true;
	}

	private async Task RunUdpTestBatchAsync(List<ServerTestItem> lstSelected, ConcurrentDictionary<string, byte> completedIds, int pageSize = 0, CancellationToken ct = default(CancellationToken))
	{
		if (pageSize <= 0)
		{
			pageSize = Math.Min(lstSelected.Count, _speedTestPageSize);
		}
		List<List<ServerTestItem>> testBatchItem = GetTestBatchItem(lstSelected, pageSize);
		List<ServerTestItem> lstFailed = new List<ServerTestItem>();
		foreach (List<ServerTestItem> lst in testBatchItem)
		{
			if (!(await RunUdpTestAsync(lst, completedIds, ct)))
			{
				lstFailed.AddRange(lst);
			}
			await Task.Delay(_delayInterval, ct);
		}
		if (lstFailed.Count > 0)
		{
			ct.ThrowIfCancellationRequested();
			await UpdateFunc("", string.Format(ResUI.SpeedtestingTestFailedPart, lstFailed.Count));
			await RunUdpTestAsync(lstFailed, completedIds, ct);
		}
	}

	private async Task<bool> RunUdpTestAsync(List<ServerTestItem> selecteds, ConcurrentDictionary<string, byte> completedIds, CancellationToken ct = default(CancellationToken))
	{
		ProcessService processService = null;
		try
		{
			_ = 2;
			try
			{
				processService = await CoreManager.Instance.LoadCoreConfigSpeedtest(selecteds);
				if (processService == null)
				{
					return false;
				}
				await Task.Delay(1000, ct);
				ParallelOptions parallelOptions = new ParallelOptions
				{
					MaxDegreeOfParallelism = selecteds.Count,
					CancellationToken = ct
				};
				await Parallel.ForEachAsync(selecteds, parallelOptions, async delegate(ServerTestItem it, CancellationToken innerCt)
				{
					if (!it.AllowTest)
					{
						await UpdateFunc(it.IndexId, ResUI.SpeedtestingSkip);
						completedIds.TryAdd(it.IndexId, 0);
						return;
					}
					try
					{
						await DoUdpTest(it, completedIds, innerCt);
					}
					catch (OperationCanceledException) when (ct.IsCancellationRequested)
					{
						throw;
					}
					catch (Exception ex4)
					{
						Logging.SaveLog(_tag, ex4);
					}
				});
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex2)
			{
				Logging.SaveLog(_tag, ex2);
			}
		}
		finally
		{
			if (processService != null)
			{
				await (processService?.StopAsync());
			}
		}
		return true;
	}

	private async Task RunMixedTestAsync(List<ServerTestItem> selecteds, ConcurrentDictionary<string, byte> completedIds, int concurrencyCount, bool blSpeedTest, CancellationToken ct = default(CancellationToken))
	{
		DownloadService downloadHandle = new DownloadService();
		ParallelOptions parallelOptions = new ParallelOptions
		{
			MaxDegreeOfParallelism = concurrencyCount,
			CancellationToken = ct
		};
		await Parallel.ForEachAsync(selecteds, parallelOptions, async delegate(ServerTestItem it, CancellationToken innerCt)
		{
			innerCt.ThrowIfCancellationRequested();
			ProcessService processService = null;
			try
			{
				_ = 5;
				try
				{
					processService = await CoreManager.Instance.LoadCoreConfigSpeedtest(it);
					if (processService == null)
					{
						await UpdateFunc(it.IndexId, "", ResUI.FailedToRunCore);
						return;
					}
					await Task.Delay(1000, innerCt);
					int num = await DoRealPing(it, completedIds, innerCt);
					if (blSpeedTest)
					{
						if (num <= 0)
						{
							await UpdateFunc(it.IndexId, "", ResUI.SpeedtestingSkip);
						}
						else
						{
							await DoSpeedTest(downloadHandle, it, completedIds, innerCt);
						}
					}
				}
				catch (OperationCanceledException) when (ct.IsCancellationRequested)
				{
					throw;
				}
				catch (Exception ex2)
				{
					Logging.SaveLog(_tag, ex2);
				}
			}
			finally
			{
				if (processService != null)
				{
					await processService.StopAsync();
				}
			}
		});
	}

	private async Task<int> DoRealPing(ServerTestItem it, ConcurrentDictionary<string, byte> completedIds, CancellationToken ct = default(CancellationToken))
	{
		WebProxy webProxy = new WebProxy($"socks5://{"127.0.0.1"}:{it.Port}");
		int responseTime = await ConnectionHandler.GetRealPingTime(webProxy, ct);
		ProfileExManager.Instance.SetTestDelay(it.IndexId, responseTime);
		await UpdateFunc(it.IndexId, responseTime.ToString());
		if (config.UiItem.HideColumnIpInfo || responseTime <= 0)
		{
			await UpdateIpInfoFunc(it.IndexId, ResUI.SpeedtestingSkip);
		}
		else
		{
			string text = (await ConnectionHandler.GetIPInfo(webProxy, ct))?.ToString() ?? "none";
			ProfileExManager.Instance.SetTestIpInfo(it.IndexId, text);
			await UpdateIpInfoFunc(it.IndexId, text);
		}
		completedIds.TryAdd(it.IndexId, 0);
		return responseTime;
	}

	private async Task DoSpeedTest(DownloadService downloadHandle, ServerTestItem it, ConcurrentDictionary<string, byte> completedIds, CancellationToken ct = default(CancellationToken))
	{
		await UpdateFunc(it.IndexId, "", ResUI.Speedtesting);
		WebProxy webProxy = new WebProxy($"socks5://{"127.0.0.1"}:{it.Port}");
		string speedTestUrl = config.SpeedTestItem.SpeedTestUrl;
		int speedTestTimeout = config.SpeedTestItem.SpeedTestTimeout;
		using CancellationTokenSource timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(speedTestTimeout));
		using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);
		CancellationToken token = linkedCts.Token;
		await downloadHandle.DownloadDataAsync(speedTestUrl, webProxy, async delegate(bool success, string msg)
		{
			decimal.TryParse(msg, out var result);
			if (result > 0m)
			{
				ProfileExManager.Instance.SetTestSpeed(it.IndexId, result);
			}
			await UpdateFunc(it.IndexId, "", msg);
		}, token);
		completedIds.TryAdd(it.IndexId, 0);
	}

	private async Task<int> DoUdpTest(ServerTestItem it, ConcurrentDictionary<string, byte> completedIds, CancellationToken ct = default(CancellationToken))
	{
		string targetServerHost;
		int responseTime = checked((int)(await UdpTestService.CreateFromTarget(config?.SpeedTestItem.UdpTestTarget, out targetServerHost).SendUdpRequestAsync(targetServerHost, it.Port, ct)).TotalMilliseconds);
		ProfileExManager.Instance.SetTestDelay(it.IndexId, responseTime);
		await UpdateFunc(it.IndexId, responseTime.ToString());
		completedIds.TryAdd(it.IndexId, 0);
		return responseTime;
	}

	private async Task<int> GetTcpingTime(string? url, int port, CancellationToken ct = default(CancellationToken))
	{
		int responseTime = -1;
		if (url.IsNullOrEmpty() || port <= 0)
		{
			return responseTime;
		}
		if (!IPAddress.TryParse(url, out IPAddress address))
		{
			address = (await Dns.GetHostEntryAsync(url, ct)).AddressList.First();
		}
		IPEndPoint iPEndPoint = new IPEndPoint(address, port);
		using Socket clientSocket = new Socket(iPEndPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
		Stopwatch timer = Stopwatch.StartNew();
		try
		{
			using CancellationTokenSource timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5L));
			using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);
			await clientSocket.ConnectAsync(iPEndPoint, linkedCts.Token).ConfigureAwait(continueOnCapturedContext: false);
			responseTime = checked((int)timer.ElapsedMilliseconds);
		}
		catch
		{
		}
		finally
		{
			timer.Stop();
		}
		return responseTime;
	}

	private List<List<ServerTestItem>> GetTestBatchItem(List<ServerTestItem> lstSelected, int pageSize)
	{
		List<List<ServerTestItem>> list = new List<List<ServerTestItem>>();
		if (lstSelected.Count == 0)
		{
			return list;
		}
		pageSize = Math.Max(pageSize, 1);
		List<ServerTestItem> list2 = lstSelected.Where((ServerTestItem t) => t.CoreType == ECoreType.Xray).ToList();
		List<ServerTestItem> list3 = lstSelected.Where((ServerTestItem t) => t.CoreType == ECoreType.sing_box).ToList();
		checked
		{
			for (int num = 0; num < (int)Math.Ceiling((double)list2.Count * 1.0 / (double)pageSize); num++)
			{
				list.Add(list2.Skip(num * pageSize).Take(pageSize).ToList());
			}
			for (int num2 = 0; num2 < (int)Math.Ceiling((double)list3.Count * 1.0 / (double)pageSize); num2++)
			{
				list.Add(list3.Skip(num2 * pageSize).Take(pageSize).ToList());
			}
			return list;
		}
	}

	private async Task UpdateFunc(string indexId, string delay, string speed = "")
	{
		await (updateFunc?.Invoke(new SpeedTestResult
		{
			IndexId = indexId,
			Delay = delay,
			Speed = speed
		}));
		if (indexId.IsNotEmpty() && speed.IsNotEmpty())
		{
			ProfileExManager.Instance.SetTestMessage(indexId, speed);
		}
	}

	private async Task UpdateIpInfoFunc(string indexId, string ip)
	{
		await (updateFunc?.Invoke(new SpeedTestResult
		{
			IndexId = indexId,
			IpInfo = ip
		}));
	}
}
