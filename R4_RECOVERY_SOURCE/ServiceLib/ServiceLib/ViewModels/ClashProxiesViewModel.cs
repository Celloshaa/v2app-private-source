using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Extensions;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class ClashProxiesViewModel : MyReactiveObject
{
	private readonly int _delayTimeout = 99999999;

	private ClashItem _clashItem = new ClashItem();

	[CompilerGenerated]
	private ClashProxyModel? _003CSelectedGroup_003Ek__BackingField;

	[CompilerGenerated]
	private ClashProxyModel? _003CSelectedDetail_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRuleModeSelected_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CSortingSelected_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAutoRefresh_003Ek__BackingField;

	public BulkObservableCollection<ClashProxyModel> ProxyGroups { get; } = new BulkObservableCollection<ClashProxyModel>();

	public BulkObservableCollection<ClashProxyModel> ProxyDetails { get; } = new BulkObservableCollection<ClashProxyModel>();

	public BulkObservableCollection<string> ClashModes { get; } = new BulkObservableCollection<string>(Enum.GetNames<ERuleMode>().ToList());

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public ClashProxyModel? SelectedGroup
	{
		get
		{
			return _003CSelectedGroup_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedGroup_003Ek__BackingField, value, "SelectedGroup");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public ClashProxyModel? SelectedDetail
	{
		get
		{
			return _003CSelectedDetail_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedDetail_003Ek__BackingField, value, "SelectedDetail");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> ProxiesReloadCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ProxyDelayTestCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> GroupProxiesDelayTestCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ProxiesSelectActivityCmd { get; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string RuleModeSelected
	{
		get
		{
			return _003CRuleModeSelected_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRuleModeSelected_003Ek__BackingField, value, "RuleModeSelected");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int SortingSelected
	{
		get
		{
			return _003CSortingSelected_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSortingSelected_003Ek__BackingField, value, "SortingSelected");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AutoRefresh
	{
		get
		{
			return _003CAutoRefresh_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAutoRefresh_003Ek__BackingField, value, "AutoRefresh");
		}
	}

	public ClashProxiesViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		ProxiesReloadCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ProxiesReload();
		});
		ProxyDelayTestCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			if (!string.IsNullOrEmpty(SelectedDetail?.Name))
			{
				await TestProxyDelay(SelectedDetail.Name);
			}
		});
		GroupProxiesDelayTestCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await TestGroupProxiesDelay();
		});
		ProxiesSelectActivityCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SetActiveProxy();
		});
		AutoRefresh = MyReactiveObject._config.ClashUIItem.ProxiesAutoRefresh;
		SortingSelected = MyReactiveObject._config.ClashUIItem.ProxiesSorting;
		RuleModeSelected = "Rule";
		(from y in this.WhenAnyValue((ClashProxiesViewModel x) => x.SelectedGroup)
			where y?.Name.IsNotEmpty() ?? false
			select y).Subscribe(delegate
		{
			RefreshProxyDetails();
		});
		(from y in this.WhenAnyValue((ClashProxiesViewModel x) => x.RuleModeSelected)
			where !string.IsNullOrEmpty(y)
			select y).Skip(1).SubscribeAsync(async delegate(string x)
		{
			await SetRuleMode(x);
		});
		(from y in this.WhenAnyValue((ClashProxiesViewModel x) => x.SortingSelected)
			where y >= 0
			select y).Subscribe(delegate
		{
			DoSortingSelected();
		});
		(from y in this.WhenAnyValue((ClashProxiesViewModel x) => x.AutoRefresh)
			where y
			select y).Subscribe(delegate
		{
			MyReactiveObject._config.ClashUIItem.ProxiesAutoRefresh = AutoRefresh;
		});
		this.WhenActivated(delegate(MultipleDisposable disposables)
		{
			CancellationDisposable cancellationDisposable = new CancellationDisposable();
			cancellationDisposable.DisposeWith(disposables);
			CancellationToken token = cancellationDisposable.Token;
			Task.Run(() => GetClashProxiesTask(token));
		});
	}

	private void DoSortingSelected()
	{
		if (SortingSelected != MyReactiveObject._config.ClashUIItem.ProxiesSorting)
		{
			MyReactiveObject._config.ClashUIItem.ProxiesSorting = SortingSelected;
		}
		RefreshProxyDetails();
	}

	public async Task ProxiesReload()
	{
		await GetClashProxies();
		await GetClashModes();
	}

	public async Task GetClashProxiesTask(CancellationToken token = default(CancellationToken))
	{
		_ = 1;
		try
		{
			int numOfExecuted = 1;
			using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(1L));
			while (await timer.WaitForNextTickAsync(token).ConfigureAwait(continueOnCapturedContext: false))
			{
				numOfExecuted = checked(numOfExecuted + 1);
				if (AutoRefresh && AppManager.Instance.ShowInTaskbar && AppManager.Instance.IsRunningCore(ECoreType.sing_box) && MyReactiveObject._config.ClashUIItem.ProxiesRefreshInterval > 0 && numOfExecuted % MyReactiveObject._config.ClashUIItem.ProxiesRefreshInterval == 0)
				{
					await GetClashProxies();
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Logging.SaveLog("GetClashProxiesTask", ex2);
		}
	}

	private async Task SetRuleMode(string mode)
	{
		await ClashApiManager.Instance.UpdateClashMode(mode);
	}

	private async Task GetClashProxies()
	{
		ClashItem clashItem = await ClashApiManager.Instance.GetProxies();
		if (!(clashItem?.IsEmpty() ?? true))
		{
			_clashItem = clashItem;
			RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
			{
				RefreshProxyGroups();
			});
		}
	}

	public async Task RefreshProxyGroups()
	{
		if (_clashItem.IsEmpty())
		{
			return;
		}
		string selectedName = SelectedGroup?.Name;
		List<ClashProxyModel> list = new List<ClashProxyModel>();
		string text = "GLOBAL";
		foreach (KeyValuePair<string, ClashProxy> kv in _clashItem.Proxies)
		{
			if (Global.allowSelectType.Contains(kv.Value.type?.ToLower()) && !(kv.Key == text))
			{
				ClashProxyModel clashProxyModel = list.FirstOrDefault((ClashProxyModel t) => t.Name == kv.Key);
				if (clashProxyModel == null || !clashProxyModel.Name.IsNotEmpty())
				{
					list.Add(new ClashProxyModel
					{
						Now = kv.Value.now,
						Name = kv.Key,
						Type = kv.Value.type
					});
				}
			}
		}
		if (_clashItem.Proxies.TryGetValue(text, out ClashProxy value))
		{
			list.Add(new ClashProxyModel
			{
				Now = value.now,
				Name = text,
				Type = value.type
			});
		}
		ProxyGroups.ReplaceRange(list);
		BulkObservableCollection<ClashProxyModel> proxyGroups = ProxyGroups;
		if (proxyGroups != null && proxyGroups.Count > 0)
		{
			SelectedGroup = ProxyGroups.FirstOrDefault((ClashProxyModel t) => t.Name == selectedName) ?? ProxyGroups.First();
		}
		else
		{
			SelectedGroup = null;
		}
		await Task.CompletedTask;
	}

	private void RefreshProxyDetails()
	{
		string text = SelectedGroup?.Name;
		if (text.IsNullOrEmpty() || _clashItem.IsEmpty())
		{
			return;
		}
		_clashItem.Proxies.TryGetValue(text, out ClashProxy value);
		if (value?.all == null)
		{
			return;
		}
		List<ClashProxyModel> list = new List<ClashProxyModel>();
		foreach (string item in value.all)
		{
			ClashProxy clashProxy = TryGetProxy(item);
			if (!(clashProxy == null))
			{
				List<ClashProxy.HistoryItem>? history = clashProxy.history;
				int num = ((history != null && history.Count > 0) ? clashProxy.history.Last().delay : (-1));
				list.Add(new ClashProxyModel
				{
					IsActive = (item == value.now),
					Name = item,
					Type = clashProxy.type,
					Delay = ((num <= 0) ? _delayTimeout : num),
					DelayName = ((num <= 0) ? string.Empty : $"{num}ms")
				});
			}
		}
		switch (SortingSelected)
		{
		case 0:
			list = list.OrderBy((ClashProxyModel t) => t.Delay).ToList();
			break;
		case 1:
			list = list.OrderBy((ClashProxyModel t) => t.Name).ToList();
			break;
		}
		ProxyDetails.ReplaceRange(list);
	}

	private ClashProxy? TryGetProxy(string? name)
	{
		if (name.IsNullOrEmpty())
		{
			return null;
		}
		_clashItem.Proxies.TryGetValue(name, out ClashProxy value);
		return value;
	}

	public async Task SetActiveProxy()
	{
		if (SelectedGroup.Name.IsNullOrEmpty() || SelectedDetail.Name.IsNullOrEmpty())
		{
			return;
		}
		string name = SelectedGroup.Name;
		if (name.IsNullOrEmpty())
		{
			return;
		}
		string name2 = SelectedDetail.Name;
		if (!name2.IsNullOrEmpty())
		{
			ClashProxy clashProxy = TryGetProxy(name);
			if ((object)clashProxy == null || !(clashProxy.type == "Selector"))
			{
				NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
				return;
			}
			await ClashApiManager.Instance.SetActiveProxy(name, name2);
			await GetClashProxies();
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
		}
	}

	private async Task GetClashModes()
	{
		List<string> list = await ClashApiManager.Instance.GetClashModes();
		if (list != null && list.Count > 0)
		{
			ClashModes.ReplaceRange(list);
			string text = await ClashApiManager.Instance.GetClashMode();
			if (!text.IsNullOrEmpty())
			{
				RuleModeSelected = text;
			}
		}
	}

	private async Task TestProxyDelay(string name)
	{
		int num = await ClashApiManager.Instance.TestDelay(name, _clashItem);
		SpeedTestResult result = new SpeedTestResult
		{
			IndexId = name,
			Delay = num.ToString()
		};
		await ProxiesDelayTestResult(result);
	}

	private async Task TestGroupProxiesDelay()
	{
		ClashProxy clashProxy = TryGetProxy(SelectedGroup.Name);
		if (Global.allowSelectType.Contains(clashProxy?.type))
		{
			ParallelOptions parallelOptions = new ParallelOptions
			{
				MaxDegreeOfParallelism = 4
			};
			await Parallel.ForEachAsync(clashProxy?.all ?? new List<string>(), parallelOptions, async delegate(string name, CancellationToken _)
			{
				await TestProxyDelay(name);
			});
		}
	}

	public async Task ProxiesDelayTestResult(SpeedTestResult result)
	{
		ClashProxyModel clashProxyModel = ProxyDetails.FirstOrDefault((ClashProxyModel it) => it.Name == result.IndexId);
		if (clashProxyModel != null)
		{
			clashProxyModel.Delay = Convert.ToInt32(result.Delay);
			clashProxyModel.DelayName = $"{clashProxyModel.Delay}ms";
			await Task.CompletedTask;
		}
	}
}
