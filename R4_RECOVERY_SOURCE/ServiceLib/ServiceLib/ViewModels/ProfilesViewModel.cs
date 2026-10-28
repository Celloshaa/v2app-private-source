using System;
using System.CodeDom.Compiler;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.Primitives.Extensions;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Events;
using ServiceLib.Handler;
using ServiceLib.Handler.Builder;
using ServiceLib.Handler.Fmt;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;
using ServiceLib.Services;

namespace ServiceLib.ViewModels;

public class ProfilesViewModel : MyReactiveObject
{
	private string _serverFilter = string.Empty;

	private readonly Dictionary<string, bool> _dicHeaderSort = new Dictionary<string, bool>();

	private SpeedtestService? _speedtestService;

	private CancellationTokenSource? _smartTestCts;

	private string? _pendingSelectIndexId;

	[CompilerGenerated]
	private string _003CSmartTestStatus_003Ek__BackingField = "Smart Test ready";

	[CompilerGenerated]
	private string _003CActiveRouteLabel_003Ek__BackingField = "Active route: none";

	[CompilerGenerated]
	private ProfileItemModel _003CSelectedProfile_003Ek__BackingField;

	[CompilerGenerated]
	private SubItem _003CSelectedSub_003Ek__BackingField;

	[CompilerGenerated]
	private SubItem _003CSelectedMoveToGroup_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CServerFilter_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CIsSmartTesting_003Ek__BackingField;

	public Interaction<string, bool> ShowYesNoInteraction { get; } = new Interaction<string, bool>();

	public Interaction<ProfileItem, bool> SaveFileDialogInteraction { get; } = new Interaction<ProfileItem, bool>();

	public Interaction<string, RxVoid> SetClipboardDataInteraction { get; } = new Interaction<string, RxVoid>();

	public Interaction<RxVoid, RxVoid> ProfilesFocusInteraction { get; } = new Interaction<RxVoid, RxVoid>();

	public Interaction<string, RxVoid> ShareServerInteraction { get; } = new Interaction<string, RxVoid>();

	public Interaction<RxVoid, RxVoid> DispatcherRefreshServersBizInteraction { get; } = new Interaction<RxVoid, RxVoid>();

	public Interaction<RxVoid, RxVoid> AdjustMainLvColWidthInteraction { get; } = new Interaction<RxVoid, RxVoid>();

	public EventChannel<RxVoid> ReloadRequested { get; } = new EventChannel<RxVoid>();

	public EventChannel<RxVoid> RefreshServersRequested { get; } = new EventChannel<RxVoid>();

	public BulkObservableCollection<ProfileItemModel> ProfileItems { get; } = new BulkObservableCollection<ProfileItemModel>();

	public BulkObservableCollection<SubItem> SubItems { get; } = new BulkObservableCollection<SubItem>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public ProfileItemModel SelectedProfile
	{
		get
		{
			return _003CSelectedProfile_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedProfile_003Ek__BackingField, value, "SelectedProfile");
		}
	}

	public IList<ProfileItemModel> SelectedProfiles { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public SubItem SelectedSub
	{
		get
		{
			return _003CSelectedSub_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedSub_003Ek__BackingField, value, "SelectedSub");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public SubItem SelectedMoveToGroup
	{
		get
		{
			return _003CSelectedMoveToGroup_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedMoveToGroup_003Ek__BackingField, value, "SelectedMoveToGroup");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ServerFilter
	{
		get
		{
			return _003CServerFilter_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CServerFilter_003Ek__BackingField, value, "ServerFilter");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SmartTestStatus
	{
		get
		{
			return _003CSmartTestStatus_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSmartTestStatus_003Ek__BackingField, value, "SmartTestStatus");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ActiveRouteLabel
	{
		get
		{
			return _003CActiveRouteLabel_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CActiveRouteLabel_003Ek__BackingField, value, "ActiveRouteLabel");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsSmartTesting
	{
		get
		{
			return _003CIsSmartTesting_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CIsSmartTesting_003Ek__BackingField, value, "IsSmartTesting");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> EditServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RemoveServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RemoveDuplicateServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> CopyServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SetDefaultServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ShareServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> GenGroupAllServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> GenGroupRegionServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveTopCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveUpCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveDownCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveBottomCmd { get; }

	public ReactiveCommand<SubItem, RxVoid> MoveToGroupCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MixedTestServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> TcpingServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RealPingServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> UdpTestServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SpeedServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SortServerResultCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RemoveInvalidServerResultCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> FastRealPingCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> Export2ClientConfigCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> Export2ClientConfigClipboardCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> Export2ShareUrlCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> Export2ShareUrlBase64Cmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> Export2InnerUriCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddSubCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> EditSubCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> DeleteSubCmd { get; }

	public ProfilesViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		IObservable<bool> canExecute = this.WhenAnyValue((ProfilesViewModel x) => x.SelectedProfile, CanOperateProfile);
		IObservable<bool> canExecute2 = this.WhenAnyValue((ProfilesViewModel x) => x.SelectedProfile, CanActivateProfile);
		(from y in this.WhenAnyValue((ProfilesViewModel x) => x.SelectedSub)
			where y != null && !y.Remarks.IsNullOrEmpty() && MyReactiveObject._config.SubIndexId != y.Id
			select y).SubscribeAsync(async delegate
		{
			await SubSelectedChangedAsync();
		});
		(from y in this.WhenAnyValue((ProfilesViewModel x) => x.SelectedMoveToGroup)
			where y != null && !y.Remarks.IsNullOrEmpty()
			select y).SubscribeAsync(async delegate
		{
			await MoveToGroup();
		});
		(from y in this.WhenAnyValue((ProfilesViewModel x) => x.ServerFilter)
			where y != null && _serverFilter != y
			select y).SubscribeAsync(async delegate
		{
			await ServerFilterChanged();
		});
		EditServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await EditServerAsync();
		}, canExecute);
		RemoveServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RemoveServerAsync();
		}, canExecute);
		RemoveDuplicateServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RemoveDuplicateServer();
		});
		CopyServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await CopyServer();
		}, canExecute);
		SetDefaultServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ActivateSelectedAsync();
		}, canExecute2);
		ShareServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ShareServerAsync();
		}, canExecute);
		GenGroupAllServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await GenGroupAllServer();
		}, canExecute);
		GenGroupRegionServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await GenGroupRegionServer();
		}, canExecute);
		MoveTopCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveServer(EMove.Top);
		}, canExecute);
		MoveUpCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveServer(EMove.Up);
		}, canExecute);
		MoveDownCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveServer(EMove.Down);
		}, canExecute);
		MoveBottomCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveServer(EMove.Bottom);
		}, canExecute);
		MoveToGroupCmd = ReactiveCommand.CreateFromTask(async delegate(SubItem sub)
		{
			SelectedMoveToGroup = sub;
		});
		FastRealPingCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RunSmartTestAsync();
		});
		MixedTestServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ServerSpeedtest(ESpeedActionType.Mixedtest);
		});
		TcpingServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ServerSpeedtest(ESpeedActionType.Tcping);
		}, canExecute);
		RealPingServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ServerSpeedtest(ESpeedActionType.Realping);
		}, canExecute);
		UdpTestServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ServerSpeedtest(ESpeedActionType.UdpTest);
		}, canExecute);
		SpeedServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ServerSpeedtest(ESpeedActionType.Speedtest);
		}, canExecute);
		SortServerResultCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SortServer("DelayVal");
		});
		RemoveInvalidServerResultCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RemoveInvalidServerResult();
		});
		Export2ClientConfigCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await Export2ClientConfigAsync(blClipboard: false);
		}, canExecute);
		Export2ClientConfigClipboardCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await Export2ClientConfigAsync(blClipboard: true);
		}, canExecute);
		Export2ShareUrlCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await Export2ShareUrlAsync(blEncode: false);
		}, canExecute);
		Export2ShareUrlBase64Cmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await Export2ShareUrlAsync(blEncode: true);
		}, canExecute);
		Export2InnerUriCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await Export2InnerUrlAsync();
		}, canExecute);
		AddSubCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await EditSubAsync(blNew: true);
		});
		EditSubCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await EditSubAsync(blNew: false);
		});
		DeleteSubCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await DeleteSubAsync();
		});
		AppEvents.DispatcherStatisticsRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate(ServerSpeedItem result)
		{
			await UpdateStatistics(result);
		});
		Init();
	}

	private async Task Init()
	{
		SelectedProfile = new ProfileItemModel();
		SelectedSub = new SubItem();
		SelectedMoveToGroup = new SubItem();
		await RefreshSubscriptions();
	}

	private void Reload()
	{
		ReloadRequested.Publish();
	}

	public async Task SetSpeedTestResult(SpeedTestResult result)
	{
		if (result.IndexId.IsNullOrEmpty())
		{
			NoticeManager.Instance.SendMessageEx(result.Delay);
			NoticeManager.Instance.Enqueue(result.Delay);
			return;
		}
		ProfileItemModel profileItemModel = ProfileItems.FirstOrDefault((ProfileItemModel it) => it.IndexId == result.IndexId);
		if (profileItemModel != null)
		{
			if (result.Delay.IsNotEmpty())
			{
				profileItemModel.Delay = result.Delay.ToInt();
				profileItemModel.DelayVal = result.Delay ?? string.Empty;
			}
			if (result.Speed.IsNotEmpty())
			{
				profileItemModel.SpeedVal = result.Speed ?? string.Empty;
			}
			if (result.IpInfo.IsNotEmpty())
			{
				profileItemModel.IpInfo = result.IpInfo ?? string.Empty;
			}
			await Task.CompletedTask;
		}
	}

	public async Task UpdateStatistics(ServerSpeedItem update)
	{
		if (!MyReactiveObject._config.GuiItem.EnableStatistics || checked(update.ProxyUp + update.ProxyDown) <= 0 || DateTime.Now.Second % 3 != 0)
		{
			return;
		}
		try
		{
			ProfileItemModel profileItemModel = ProfileItems.FirstOrDefault((ProfileItemModel it) => it.IndexId == update.IndexId);
			if (profileItemModel != null)
			{
				profileItemModel.TodayDown = Utils.HumanFy(update.TodayDown);
				profileItemModel.TodayUp = Utils.HumanFy(update.TodayUp);
				profileItemModel.TotalDown = Utils.HumanFy(update.TotalDown);
				profileItemModel.TotalUp = Utils.HumanFy(update.TotalUp);
			}
		}
		catch
		{
		}
		await Task.CompletedTask;
	}

	private async Task SubSelectedChangedAsync()
	{
		MyReactiveObject._config.SubIndexId = SelectedSub?.Id;
		await RefreshServers();
		await ProfilesFocusInteraction.HandleSafe(RxVoid.Default, default(RxVoid), "SubSelectedChangedAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 353);
	}

	private async Task ServerFilterChanged()
	{
		_serverFilter = ServerFilter;
		if (_serverFilter.IsNullOrEmpty())
		{
			await RefreshServers();
		}
	}

	public async Task RefreshServers()
	{
		RefreshServersRequested.Publish();
		await Task.CompletedTask;
	}

	public async Task RefreshServersBiz()
	{
		string previousSelectionId = SelectedProfile?.IndexId;
		List<ProfileItemModel> list = await GetProfileItemsEx(MyReactiveObject._config.SubIndexId, _serverFilter);
		ProfileItems.ReplaceRange(list ?? new List<ProfileItemModel>());
		if (list != null && list.Count > 0)
		{
			ProfileItemModel profileItemModel = null;
			if (!_pendingSelectIndexId.IsNullOrEmpty())
			{
				profileItemModel = list.FirstOrDefault((ProfileItemModel t) => t.IndexId == _pendingSelectIndexId);
				_pendingSelectIndexId = null;
			}
			if (profileItemModel == null)
			{
				profileItemModel = (previousSelectionId.IsNullOrEmpty() ? null : list.FirstOrDefault((ProfileItemModel t) => t.IndexId == previousSelectionId));
			}
			if (profileItemModel == null)
			{
				profileItemModel = list.FirstOrDefault((ProfileItemModel t) => t.IsActive);
			}
			if (profileItemModel == null)
			{
				profileItemModel = list.FirstOrDefault((ProfileItemModel t) => t.IndexId == MyReactiveObject._config.IndexId);
			}
			SelectedProfile = profileItemModel ?? list.First();
		}
		await RefreshActiveRouteLabelAsync();
		await DispatcherRefreshServersBizInteraction.HandleSafe(RxVoid.Default, default(RxVoid), "RefreshServersBiz", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 397);
	}

	public async Task RefreshSubscriptions()
	{
		List<SubItem> list = await AppManager.Instance.SubItems();
		list.Insert(0, new SubItem
		{
			Remarks = ResUI.AllGroupServers
		});
		SubItems.ReplaceRange(list);
		SelectedSub = (MyReactiveObject._config.SubIndexId.IsNotEmpty() ? list.FirstOrDefault((SubItem t) => t.Id == MyReactiveObject._config.SubIndexId) : null) ?? list.FirstOrDefault();
	}

	public async Task AdjustMainLvColWidth()
	{
		await AdjustMainLvColWidthInteraction.HandleSafe(RxVoid.Default, default(RxVoid), "AdjustMainLvColWidth", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 414);
	}

	private async Task<List<ProfileItemModel>?> GetProfileItemsEx(string subid, string filter)
	{
		List<ProfileItemModel> lstModel = await AppManager.Instance.ProfileModels(MyReactiveObject._config.SubIndexId, filter);
		await ConfigHandler.SetDefaultServer(MyReactiveObject._config, lstModel);
		List<ServerStatItem> lstServerStat = (MyReactiveObject._config.GuiItem.EnableStatistics ? StatisticsManager.Instance.ServerStat : null) ?? new List<ServerStatItem>();
		ConcurrentBag<ProfileExItem> inner = await ProfileExManager.Instance.GetProfileExs();
		lstModel = (from t in (from t in lstModel
				join t2 in lstServerStat on t.IndexId equals t2.IndexId into t2b
				from t22 in t2b.DefaultIfEmpty()
				join t3 in inner on t.IndexId equals t3.IndexId into t3b
				select new { _003C_003Eh__TransparentIdentifier1, t3b }).SelectMany(_003C_003Eh__TransparentIdentifier2 => _003C_003Eh__TransparentIdentifier2.t3b.DefaultIfEmpty(), (_003C_003Eh__TransparentIdentifier2, ProfileExItem t33) =>
			{
				ProfileItemModel obj = new ProfileItemModel
				{
					IndexId = _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.IndexId,
					ConfigType = _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.ConfigType,
					Remarks = _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.Remarks,
					Address = ((_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.ConfigType == EConfigType.SlipNet) ? SlipNetFmt.MaskUri(_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.Address) : _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.Address),
					Port = ((_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.ConfigType != EConfigType.SlipNet) ? _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.Port : 0),
					Network = _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.Network,
					StreamSecurity = _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.StreamSecurity,
					Subid = _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.Subid,
					SubRemarks = _003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.SubRemarks,
					IsActive = (_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1._003C_003Eh__TransparentIdentifier0.t.IndexId == MyReactiveObject._config.IndexId),
					Sort = (t33?.Sort ?? 0),
					Delay = (t33?.Delay ?? 0),
					Speed = (t33?.Speed ?? 0m)
				};
				obj.DelayVal = ((t33 == null || t33.Delay != 0) ? $"{t33?.Delay}" : string.Empty);
				obj.SpeedVal = ((t33 != null && t33.Speed > default(decimal)) ? $"{t33?.Speed}" : (t33?.Message ?? string.Empty));
				obj.IpInfo = t33?.IpInfo ?? string.Empty;
				obj.TodayDown = ((_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1.t22 == null) ? "" : Utils.HumanFy(_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1.t22.TodayDown));
				obj.TodayUp = ((_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1.t22 == null) ? "" : Utils.HumanFy(_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1.t22.TodayUp));
				obj.TotalDown = ((_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1.t22 == null) ? "" : Utils.HumanFy(_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1.t22.TotalDown));
				obj.TotalUp = ((_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1.t22 == null) ? "" : Utils.HumanFy(_003C_003Eh__TransparentIdentifier2._003C_003Eh__TransparentIdentifier1.t22.TotalUp));
				return obj;
			})
			orderby t.Sort
			select t).ToList();
		return await AddConnectionConditionRowsAsync(lstModel);
	}

	private async Task<List<ProfileItemModel>> AddConnectionConditionRowsAsync(List<ProfileItemModel> parentRows)
	{
		if (parentRows.Count == 0)
		{
			return parentRows;
		}
		Dictionary<string, ProfileItem> dictionary = (await AppManager.Instance.GetProfileItemsOrderedByIndexIds(parentRows.Select((ProfileItemModel x) => x.IndexId))).Where((ProfileItem x) => !x.IndexId.IsNullOrEmpty()).ToDictionary<ProfileItem, string>((ProfileItem x) => x.IndexId, StringComparer.Ordinal);
		IReadOnlyDictionary<string, ConnectionLabPairResult> results = ConnectionLabManager.Instance.ResultSnapshot();
		List<ProfileItemModel> list = new List<ProfileItemModel>(checked(parentRows.Count * 4));
		foreach (ProfileItemModel parentRow in parentRows)
		{
			if (!dictionary.TryGetValue(parentRow.IndexId, out var value))
			{
				list.Add(parentRow);
				continue;
			}
			ConnectionLabNodeItem connectionLabNodeItem = ConnectionLabManager.BuildMatrix(new global::_003C_003Ez__ReadOnlySingleElementList<ProfileItem>(value), results).Single();
			parentRow.CanResolveDomains = connectionLabNodeItem.CanResolveDomains;
			string activeStrategyId = ((parentRow.IndexId == MyReactiveObject._config.IndexId) ? ConnectionLabManager.GetActiveStrategyId(value, MyReactiveObject._config) : string.Empty);
			if (connectionLabNodeItem.Strategies.Any((ConnectionLabStrategyItem strategy) => strategy.StrategyId == activeStrategyId))
			{
				parentRow.IsActive = false;
			}
			list.Add(parentRow);
			foreach (ConnectionLabStrategyItem strategy in connectionLabNodeItem.Strategies)
			{
				list.Add(CreateConditionRow(parentRow, strategy, strategy.StrategyId == activeStrategyId));
			}
		}
		return list;
	}

	internal static ProfileItemModel CreateConditionRow(ProfileItemModel parent, ConnectionLabStrategyItem strategy, bool isActive = false)
	{
		string text = ((!strategy.ElapsedMs.HasValue) ? string.Empty : $" · {strategy.ElapsedMs} ms");
		string text2 = strategy.Status?.ToString().ToUpperInvariant() ?? "NOT TESTED";
		return new ProfileItemModel
		{
			IndexId = "condition:" + parent.IndexId + ":" + strategy.StrategyId,
			ConfigType = parent.ConfigType,
			IsActive = isActive,
			IsConnectionCondition = true,
			ParentIndexId = parent.IndexId,
			ConnectionStrategyId = strategy.StrategyId,
			ConnectionStrategyName = strategy.StrategyName,
			ConnectionState = text2,
			ConnectionEvidence = strategy.Evidence,
			Remarks = "    ↳ " + strategy.StrategyName,
			Address = string.Empty,
			Port = 0,
			Network = string.Empty,
			StreamSecurity = string.Empty,
			Subid = parent.Subid,
			SubRemarks = string.Empty,
			Sort = parent.Sort,
			Delay = (strategy.ElapsedMs.HasValue ? checked((int)Math.Min(2147483647L, strategy.ElapsedMs.Value)) : 0),
			DelayVal = text2 + text,
			SpeedVal = (strategy.IsBest ? "BEST" : string.Empty),
			IpInfo = strategy.Evidence
		};
	}

	private async Task<List<ProfileItem>?> GetProfileItems(bool latest)
	{
		List<ProfileItem> lstSelected = new List<ProfileItem>();
		if (SelectedProfiles == null || SelectedProfiles.Count <= 0)
		{
			return null;
		}
		List<ProfileItemModel> list = (from t in SelectedProfiles.Where(CanOperateProfile)
			orderby t.Sort
			select t).ToList();
		List<string> list2 = (from id in list.Select(GetProfileIndexId)
			where !id.IsNullOrEmpty()
			select id).Distinct<string>(StringComparer.Ordinal).ToList();
		if (list2.Count == 0)
		{
			return null;
		}
		if (latest || list.Any((ProfileItemModel t) => t.IsConnectionCondition || t.ConfigType == EConfigType.SlipNet))
		{
			List<ProfileItem> list3 = lstSelected;
			list3.AddRange(await AppManager.Instance.GetProfileItemsOrderedByIndexIds(list2));
		}
		else
		{
			lstSelected = JsonUtils.Deserialize<List<ProfileItem>>(JsonUtils.Serialize(list));
		}
		return lstSelected;
	}

	public async Task EditServerAsync()
	{
		string profileIndexId = GetProfileIndexId(SelectedProfile);
		if (profileIndexId.IsNullOrEmpty())
		{
			return;
		}
		ProfileItem item = await AppManager.Instance.GetProfileItem(profileIndexId);
		if (item == null)
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			return;
		}
		EConfigType configType = item.ConfigType;
		new bool?(false);
		bool? flag;
		if (configType == EConfigType.SlipNet)
		{
			SlipNetViewModel vm = new SlipNetViewModel(item);
			flag = await AppManager.Instance.WindowDialog.ShowDialogAsync(vm);
		}
		else if ((configType == EConfigType.Custom || configType == EConfigType.Outbound) ? true : false)
		{
			AddServer2ViewModel vm2 = new AddServer2ViewModel(item);
			flag = await AppManager.Instance.WindowDialog.ShowDialogAsync(vm2);
		}
		else if (configType.IsGroupType())
		{
			AddGroupServerViewModel vm3 = new AddGroupServerViewModel(item);
			flag = await AppManager.Instance.WindowDialog.ShowDialogAsync(vm3);
		}
		else
		{
			AddServerViewModel vm4 = new AddServerViewModel(item);
			flag = await AppManager.Instance.WindowDialog.ShowDialogAsync(vm4);
		}
		if (flag == true)
		{
			await RefreshServers();
			if (item.IndexId == MyReactiveObject._config.IndexId)
			{
				Reload();
			}
		}
	}

	public async Task RemoveServerAsync()
	{
		List<ProfileItem> lstSelected = await GetProfileItems(latest: true);
		if (lstSelected != null && await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer, defaultValue: false, "RemoveServerAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 624))
		{
			bool exists = lstSelected.Exists((ProfileItem t) => t.IndexId == MyReactiveObject._config.IndexId);
			await ConfigHandler.RemoveServers(MyReactiveObject._config, lstSelected);
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			if (lstSelected.Count == ProfileItems.Count((ProfileItemModel x) => !x.IsConnectionCondition))
			{
				ProfileItems.Clear();
			}
			await RefreshServers();
			if (exists)
			{
				Reload();
			}
		}
	}

	private async Task RemoveDuplicateServer()
	{
		if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer, defaultValue: false, "RemoveDuplicateServer", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 645))
		{
			Tuple<int, int> tuple = await ConfigHandler.DedupServerList(MyReactiveObject._config, MyReactiveObject._config.SubIndexId);
			if (tuple.Item1 > 0 || tuple.Item2 > 0)
			{
				await RefreshServers();
				Reload();
			}
			NoticeManager.Instance.Enqueue(string.Format(ResUI.RemoveDuplicateServerResult, tuple.Item1, tuple.Item2));
		}
	}

	private async Task CopyServer()
	{
		List<ProfileItem> list = await GetProfileItems(latest: true);
		if (list != null && await ConfigHandler.CopyServer(MyReactiveObject._config, list) == 0)
		{
			await RefreshServers();
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
		}
	}

	public async Task SetDefaultServer()
	{
		if (!(SelectedProfile?.IsConnectionCondition ?? false) && !string.IsNullOrEmpty(SelectedProfile?.IndexId))
		{
			await SetDefaultServer(SelectedProfile.IndexId);
		}
	}

	public async Task SetDefaultServer(string? indexId)
	{
		if (!indexId.IsNullOrEmpty() && !(indexId == MyReactiveObject._config.IndexId))
		{
			if (await AppManager.Instance.GetProfileItem(indexId) == null)
			{
				NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			}
			else if (await ConfigHandler.SetDefaultServerIndex(MyReactiveObject._config, indexId) == 0)
			{
				await RefreshServers();
				Reload();
			}
		}
	}

	public async Task ShareServerAsync()
	{
		ProfileItem profileItem = await AppManager.Instance.GetProfileItem(GetProfileIndexId(SelectedProfile));
		if (profileItem == null)
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			return;
		}
		string shareUri = FmtHandler.GetShareUri(profileItem);
		if (!shareUri.IsNullOrEmpty())
		{
			await ShareServerInteraction.HandleSafe(shareUri, default(RxVoid), "ShareServerAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 721);
		}
	}

	private async Task GenGroupAllServer()
	{
		RetResult retResult = await ConfigHandler.AddGroupAllServer(MyReactiveObject._config, SelectedSub);
		if (!retResult.Success)
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
			return;
		}
		_pendingSelectIndexId = retResult.Data?.ToString();
		await RefreshServers();
	}

	private async Task GenGroupRegionServer()
	{
		RetResult retResult = await ConfigHandler.AddGroupRegionServer(MyReactiveObject._config, SelectedSub);
		if (!retResult.Success)
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
			return;
		}
		_pendingSelectIndexId = (retResult.Data as List<string>)?.FirstOrDefault();
		await RefreshServers();
	}

	public async Task SortServer(string colName)
	{
		if (!colName.IsNullOrEmpty())
		{
			_dicHeaderSort.TryAdd(colName, value: true);
			_dicHeaderSort.TryGetValue(colName, out var asc);
			if (await ConfigHandler.SortServers(MyReactiveObject._config, MyReactiveObject._config.SubIndexId, colName, asc) == 0)
			{
				_dicHeaderSort[colName] = !asc;
				await RefreshServers();
			}
		}
	}

	public async Task RemoveInvalidServerResult()
	{
		int count = await ConfigHandler.RemoveInvalidServerResult(MyReactiveObject._config, MyReactiveObject._config.SubIndexId);
		await RefreshServers();
		NoticeManager.Instance.Enqueue(string.Format(ResUI.RemoveInvalidServerResultTip, count));
	}

	private async Task MoveToGroup()
	{
		List<ProfileItem> list = await GetProfileItems(latest: true);
		if (list != null)
		{
			await ConfigHandler.MoveToGroup(MyReactiveObject._config, list, SelectedMoveToGroup.Id);
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			await RefreshServers();
			SelectedMoveToGroup = null;
			SelectedMoveToGroup = new SubItem();
		}
	}

	public async Task MoveServer(EMove eMove)
	{
		List<string> list = (from t in ProfileItems.Where((ProfileItemModel t) => !t.IsConnectionCondition).ToList()
			select t.IndexId).ToList();
		int num = list.IndexOf(GetProfileIndexId(SelectedProfile));
		if (num < 0)
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
		}
		else if (await ConfigHandler.MoveServer(MyReactiveObject._config, list, num, eMove) == 0)
		{
			await RefreshServers();
		}
	}

	public async Task MoveServerTo(int startIndex, ProfileItemModel targetItem)
	{
		if (targetItem.IsConnectionCondition)
		{
			return;
		}
		List<ProfileItemModel> list = ProfileItems.Where((ProfileItemModel t) => !t.IsConnectionCondition).ToList();
		int num = list.IndexOf(targetItem);
		if (startIndex >= 0 && num >= 0 && startIndex != num)
		{
			List<string> lstProfile = list.Select((ProfileItemModel t) => t.IndexId).ToList();
			if (await ConfigHandler.MoveServer(MyReactiveObject._config, lstProfile, startIndex, EMove.Position, num) == 0)
			{
				await RefreshServers();
			}
		}
	}

	public static string GetProfileIndexId(ProfileItemModel? profile)
	{
		if (profile == null)
		{
			return string.Empty;
		}
		if (!profile.IsConnectionCondition)
		{
			return profile.IndexId;
		}
		return profile.ParentIndexId;
	}

	internal static bool CanOperateProfile(ProfileItemModel? profile)
	{
		return !GetProfileIndexId(profile).IsNullOrEmpty();
	}

	internal static bool CanActivateProfile(ProfileItemModel? profile)
	{
		if (profile == null)
		{
			return false;
		}
		if (!profile.IsConnectionCondition)
		{
			return !profile.IndexId.IsNullOrEmpty();
		}
		if (!profile.ParentIndexId.IsNullOrEmpty())
		{
			return !profile.ConnectionStrategyId.IsNullOrEmpty();
		}
		return false;
	}

	public async Task ActivateSelectedAsync()
	{
		if (SelectedProfile != null)
		{
			if (!SelectedProfile.IsConnectionCondition)
			{
				await SetDefaultServer();
				return;
			}
			_pendingSelectIndexId = SelectedProfile.IndexId;
			(bool, string) tuple = await ConnectionLabManager.Instance.ConnectPairAsync(SelectedProfile.ParentIndexId, SelectedProfile.ConnectionStrategyId);
			SmartTestStatus = tuple.Item2;
			NoticeManager.Instance.Enqueue(tuple.Item2);
			await RefreshServersBiz();
			await RefreshActiveRouteLabelAsync();
		}
	}

	public async Task RunSmartTestAsync()
	{
		if (IsSmartTesting)
		{
			return;
		}
		List<string> indexIds = (from x in ProfileItems
			where !x.IsConnectionCondition
			select x.IndexId into x
			where !x.IsNullOrEmpty()
			select x).ToList();
		List<ProfileItem> list = await AppManager.Instance.GetProfileItemsOrderedByIndexIds(indexIds);
		if (list.Count == 0)
		{
			SmartTestStatus = "No configurations to test.";
			return;
		}
		_smartTestCts?.Dispose();
		_smartTestCts = new CancellationTokenSource();
		IsSmartTesting = true;
		SmartTestStatus = "Smart Test · preparing…";
		Progress<ConnectionLabProgressUpdate> progress = new Progress<ConnectionLabProgressUpdate>(ApplySmartTestProgress);
		try
		{
			_ = 1;
			try
			{
				SmartTestStatus = (await ConnectionLabManager.Instance.RunAllAsync(list, _smartTestCts.Token, progress)).Summary;
			}
			catch (OperationCanceledException)
			{
				SmartTestStatus = "Smart Test cancelled · cleanup completed.";
			}
		}
		finally
		{
			IsSmartTesting = false;
			await RefreshServersBiz();
			await RefreshActiveRouteLabelAsync();
		}
	}

	private void ApplySmartTestProgress(ConnectionLabProgressUpdate update)
	{
		ProfileItemModel profileItemModel = ProfileItems.FirstOrDefault((ProfileItemModel x) => x.IsConnectionCondition && x.ParentIndexId == update.NodeId && x.ConnectionStrategyId == update.StrategyId);
		if (profileItemModel != null)
		{
			string text = ApplySmartTestProgressToRow(profileItemModel, update);
			if (!text.IsNullOrEmpty())
			{
				SmartTestStatus = text;
			}
		}
	}

	internal static string? ApplySmartTestProgressToRow(ProfileItemModel row, ConnectionLabProgressUpdate update)
	{
		switch (update.State)
		{
		case ConnectionLabProgressState.Queued:
			row.ConnectionState = "QUEUED";
			row.Delay = 0;
			row.DelayVal = "QUEUED";
			row.ConnectionEvidence = string.Empty;
			row.IpInfo = string.Empty;
			return null;
		case ConnectionLabProgressState.Testing:
			row.ConnectionState = "TESTING";
			row.Delay = 0;
			row.DelayVal = "TESTING…";
			return $"Smart Test · {update.CompletedCount}/{update.TotalCount} · testing {row.ConnectionStrategyName}";
		case ConnectionLabProgressState.Completed:
		{
			ConnectionLabPairResult result = update.Result;
			if ((object)result != null)
			{
				row.ConnectionState = result.Status.ToString().ToUpperInvariant();
				row.Delay = checked((int)Math.Min(2147483647L, result.ElapsedMs));
				row.DelayVal = $"{row.ConnectionState} · {result.ElapsedMs} ms";
				row.ConnectionEvidence = result.Evidence;
				row.IpInfo = result.Evidence;
				return $"Smart Test · {update.CompletedCount}/{update.TotalCount} · {row.ConnectionState}";
			}
			break;
		}
		}
		return null;
	}

	public void CancelSmartTest()
	{
		_smartTestCts?.Cancel();
	}

	private async Task RefreshActiveRouteLabelAsync()
	{
		ProfileItem profileItem = await ConfigHandler.GetDefaultServer(MyReactiveObject._config);
		if (profileItem == null)
		{
			ActiveRouteLabel = "Active route: none";
			return;
		}
		string activeStrategyId = ConnectionLabManager.GetActiveStrategyId(profileItem, MyReactiveObject._config);
		string value = ConnectionLabManager.BuildPhase1Strategies(profileItem).FirstOrDefault((ConnectionLabStrategyItem x) => x.StrategyId == activeStrategyId)?.StrategyName ?? BypassProfileManager.GetDisplayName(activeStrategyId);
		ActiveRouteLabel = $"{(CoreManager.Instance.IsRunning ? "Active" : "Selected")}: {profileItem.Remarks} → {value}";
	}

	public async Task ServerSpeedtest(ESpeedActionType actionType)
	{
		bool flag = actionType == ESpeedActionType.Realping;
		if (flag)
		{
			flag = await RunSelectedConnectionConditionTestAsync();
		}
		if (flag)
		{
			return;
		}
		ESpeedActionType eSpeedActionType = actionType;
		List<ProfileItem> list;
		if ((uint)(eSpeedActionType - 4) <= 1u)
		{
			if (actionType == ESpeedActionType.FastRealping)
			{
				actionType = ESpeedActionType.Realping;
			}
			list = JsonUtils.Deserialize<List<ProfileItem>>(JsonUtils.Serialize(from t in ProfileItems
				where !t.IsConnectionCondition
				orderby t.Sort
				select t));
		}
		else
		{
			list = await GetProfileItems(latest: false);
		}
		if (list == null || list.Count <= 0)
		{
			return;
		}
		if (_speedtestService == null)
		{
			_speedtestService = new SpeedtestService(MyReactiveObject._config, async delegate(SpeedTestResult result)
			{
				RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
				{
					SetSpeedTestResult(result);
				});
				await Task.CompletedTask;
			});
		}
		_speedtestService?.RunLoop(actionType, list);
	}

	private async Task<bool> RunSelectedConnectionConditionTestAsync()
	{
		ProfileItemModel selected = SelectedProfile;
		if (selected == null || (!selected.IsConnectionCondition && selected.ConfigType != EConfigType.SlipNet))
		{
			return false;
		}
		ProfileItem node = await AppManager.Instance.GetProfileItem(GetProfileIndexId(selected));
		if (node == null)
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			return true;
		}
		string strategyId = (selected.IsConnectionCondition ? selected.ConnectionStrategyId : ConnectionLabManager.GetActiveStrategyId(node, MyReactiveObject._config));
		ProfileItemModel targetRow = (selected.IsConnectionCondition ? selected : ProfileItems.FirstOrDefault((ProfileItemModel x) => x.IsConnectionCondition && x.ParentIndexId == node.IndexId && x.ConnectionStrategyId == strategyId));
		Progress<ConnectionLabProgressUpdate> progress = new Progress<ConnectionLabProgressUpdate>(delegate(ConnectionLabProgressUpdate update)
		{
			if (targetRow != null)
			{
				string text = ApplySmartTestProgressToRow(targetRow, update);
				if (!text.IsNullOrEmpty())
				{
					SmartTestStatus = text;
				}
			}
		});
		try
		{
			SmartTestStatus = "Testing " + node.Remarks + " · " + selected.ConnectionStrategyName;
			ConnectionLabPairResult connectionLabPairResult = await ConnectionLabManager.Instance.RunPairAsync(node, strategyId, CancellationToken.None, progress);
			if (!selected.IsConnectionCondition)
			{
				selected.Delay = checked((int)Math.Min(2147483647L, connectionLabPairResult.ElapsedMs));
				selected.DelayVal = ((connectionLabPairResult.Status == BypassTestStatus.Pass) ? connectionLabPairResult.ElapsedMs.ToString() : $"{connectionLabPairResult.Status.ToString().ToUpperInvariant()} · {connectionLabPairResult.ElapsedMs} ms");
				selected.IpInfo = connectionLabPairResult.Evidence;
			}
			SmartTestStatus = $"{node.Remarks} · {connectionLabPairResult.StrategyName} · {connectionLabPairResult.Status.ToString().ToUpperInvariant()} · {connectionLabPairResult.ElapsedMs} ms";
		}
		catch (OperationCanceledException)
		{
			SmartTestStatus = "Connection test cancelled.";
		}
		return true;
	}

	public void ServerSpeedtestStop()
	{
		CancelSmartTest();
		_speedtestService?.ExitLoop();
	}

	private async Task Export2ClientConfigAsync(bool blClipboard)
	{
		ProfileItem item = await AppManager.Instance.GetProfileItem(GetProfileIndexId(SelectedProfile));
		if (item == null)
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			return;
		}
		var (context, nodeValidatorResult2) = await CoreConfigContextBuilder.Build(MyReactiveObject._config, item);
		if (NoticeManager.Instance.NotifyValidatorResult(nodeValidatorResult2) && !nodeValidatorResult2.Success)
		{
			return;
		}
		if (blClipboard)
		{
			RetResult retResult = await CoreConfigHandler.GenerateClientConfig(context, null);
			if (!retResult.Success)
			{
				NoticeManager.Instance.Enqueue(retResult.Msg);
				return;
			}
			await SetClipboardDataInteraction.HandleSafe((string)retResult.Data, default(RxVoid), "Export2ClientConfigAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 1109);
			NoticeManager.Instance.SendMessage(ResUI.OperationSuccess);
		}
		else
		{
			await SaveFileDialogInteraction.HandleSafe(item, defaultValue: false, "Export2ClientConfigAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 1115);
		}
	}

	public async Task Export2ClientConfigResult(string fileName, ProfileItem item)
	{
		if (fileName.IsNullOrEmpty())
		{
			return;
		}
		var (context, nodeValidatorResult2) = await CoreConfigContextBuilder.Build(MyReactiveObject._config, item);
		if (!NoticeManager.Instance.NotifyValidatorResult(nodeValidatorResult2) || nodeValidatorResult2.Success)
		{
			RetResult retResult = await CoreConfigHandler.GenerateClientConfig(context, fileName);
			if (!retResult.Success)
			{
				NoticeManager.Instance.Enqueue(retResult.Msg);
			}
			else
			{
				NoticeManager.Instance.SendMessageAndEnqueue(string.Format(ResUI.SaveClientConfigurationIn, fileName));
			}
		}
	}

	public async Task Export2ShareUrlAsync(bool blEncode)
	{
		List<ProfileItem> list = await GetProfileItems(latest: true);
		if (list == null)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (ProfileItem item in list)
		{
			string shareUri = FmtHandler.GetShareUri(item);
			if (!shareUri.IsNullOrEmpty())
			{
				stringBuilder.Append(shareUri);
				stringBuilder.AppendLine();
			}
		}
		if (stringBuilder.Length > 0)
		{
			if (!blEncode)
			{
				await SetClipboardDataInteraction.HandleSafe(stringBuilder.ToString(), default(RxVoid), "Export2ShareUrlAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 1168);
			}
			else
			{
				await SetClipboardDataInteraction.HandleSafe(Utils.Base64Encode(stringBuilder.ToString()), default(RxVoid), "Export2ShareUrlAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 1164);
			}
			NoticeManager.Instance.SendMessage(ResUI.BatchExportURLSuccessfully);
		}
	}

	public async Task Export2InnerUrlAsync()
	{
		List<ProfileItem> lstSelected = await GetProfileItems(latest: true);
		if (lstSelected != null)
		{
			string result = string.Empty;
			await Task.Run(delegate
			{
				result = InnerFmt.ToUri(lstSelected);
			});
			if (!result.IsNullOrEmpty())
			{
				await SetClipboardDataInteraction.HandleSafe(result, default(RxVoid), "Export2InnerUrlAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 1191);
				NoticeManager.Instance.SendMessage(ResUI.BatchExportURLSuccessfully);
			}
			else
			{
				NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
			}
		}
	}

	private async Task EditSubAsync(bool blNew)
	{
		SubItem subItem;
		if (blNew)
		{
			subItem = new SubItem();
		}
		else
		{
			subItem = await AppManager.Instance.GetSubItem(MyReactiveObject._config.SubIndexId);
			if (subItem == null)
			{
				return;
			}
		}
		SubEditViewModel vm = new SubEditViewModel(subItem);
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			await RefreshSubscriptions();
			await SubSelectedChangedAsync();
		}
	}

	private async Task DeleteSubAsync()
	{
		SubItem item = await AppManager.Instance.GetSubItem(MyReactiveObject._config.SubIndexId);
		if (item != null && await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer, defaultValue: false, "DeleteSubAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesViewModel.cs", 1235))
		{
			await ConfigHandler.DeleteSubItem(MyReactiveObject._config, item.Id);
			await RefreshSubscriptions();
			await SubSelectedChangedAsync();
		}
	}
}
