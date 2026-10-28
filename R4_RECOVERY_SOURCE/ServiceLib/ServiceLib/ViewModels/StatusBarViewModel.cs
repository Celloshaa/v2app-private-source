using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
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
using ServiceLib.Handler.SysProxy;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class StatusBarViewModel : MyReactiveObject
{
	private static readonly Lazy<StatusBarViewModel> _instance = new Lazy<StatusBarViewModel>(() => new StatusBarViewModel());

	private bool _refreshingBypassProfile;

	[CompilerGenerated]
	private RoutingItem _003CSelectedRouting_003Ek__BackingField;

	[CompilerGenerated]
	private ComboItem _003CSelectedServer_003Ek__BackingField;

	[CompilerGenerated]
	private ComboItem _003CSelectedBypassProfile_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlServers_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlSystemProxyClear_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlSystemProxySet_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlSystemProxyNothing_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlSystemProxyPac_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlRouting_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CSystemProxySelected_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlSystemProxyPacVisible_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CInboundDisplay_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CInboundLanDisplay_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRunningServerDisplay_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRunningServerToolTipText_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRunningInfoDisplay_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSpeedProxyDisplay_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSpeedDirectDisplay_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableTun_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlIsNonWindows_003Ek__BackingField;

	public Interaction<string, RxVoid> SetClipboardDataInteraction { get; } = new Interaction<string, RxVoid>();

	public Interaction<RxVoid, string?> PasswordInputInteraction { get; } = new Interaction<RxVoid, string>();

	public Interaction<RxVoid, RxVoid> DispatcherRefreshIconInteraction { get; } = new Interaction<RxVoid, RxVoid>();

	public EventChannel<bool> SubscriptionsUpdateRequested { get; } = new EventChannel<bool>();

	public EventChannel<bool?> ShowHideWindowRequested { get; } = new EventChannel<bool?>();

	public static StatusBarViewModel Instance => _instance.Value;

	public EventChannel<string> SetDefaultServerRequested { get; } = new EventChannel<string>();

	public EventChannel<RxVoid> ReloadRequested { get; } = new EventChannel<RxVoid>();

	public EventChannel<RxVoid> AddServerViaScanRequested { get; } = new EventChannel<RxVoid>();

	public EventChannel<RxVoid> AddServerViaClipboardRequested { get; } = new EventChannel<RxVoid>();

	public BulkObservableCollection<RoutingItem> RoutingItems { get; } = new BulkObservableCollection<RoutingItem>();

	public BulkObservableCollection<ComboItem> Servers { get; } = new BulkObservableCollection<ComboItem>();

	public BulkObservableCollection<ComboItem> BypassProfiles { get; } = new BulkObservableCollection<ComboItem>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public RoutingItem SelectedRouting
	{
		get
		{
			return _003CSelectedRouting_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedRouting_003Ek__BackingField, value, "SelectedRouting");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public ComboItem SelectedServer
	{
		get
		{
			return _003CSelectedServer_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedServer_003Ek__BackingField, value, "SelectedServer");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public ComboItem SelectedBypassProfile
	{
		get
		{
			return _003CSelectedBypassProfile_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedBypassProfile_003Ek__BackingField, value, "SelectedBypassProfile");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlServers
	{
		get
		{
			return _003CBlServers_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlServers_003Ek__BackingField, value, "BlServers");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> AddServerViaClipboardCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddServerViaScanCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubUpdateCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubUpdateViaProxyCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> CopyProxyCmdToClipboardCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> NotifyLeftClickCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ShowWindowCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> HideWindowCmd { get; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlSystemProxyClear
	{
		get
		{
			return _003CBlSystemProxyClear_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlSystemProxyClear_003Ek__BackingField, value, "BlSystemProxyClear");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlSystemProxySet
	{
		get
		{
			return _003CBlSystemProxySet_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlSystemProxySet_003Ek__BackingField, value, "BlSystemProxySet");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlSystemProxyNothing
	{
		get
		{
			return _003CBlSystemProxyNothing_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlSystemProxyNothing_003Ek__BackingField, value, "BlSystemProxyNothing");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlSystemProxyPac
	{
		get
		{
			return _003CBlSystemProxyPac_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlSystemProxyPac_003Ek__BackingField, value, "BlSystemProxyPac");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> SystemProxyClearCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SystemProxySetCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SystemProxyNothingCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SystemProxyPacCmd { get; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlRouting
	{
		get
		{
			return _003CBlRouting_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlRouting_003Ek__BackingField, value, "BlRouting");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int SystemProxySelected
	{
		get
		{
			return _003CSystemProxySelected_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSystemProxySelected_003Ek__BackingField, value, "SystemProxySelected");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlSystemProxyPacVisible
	{
		get
		{
			return _003CBlSystemProxyPacVisible_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlSystemProxyPacVisible_003Ek__BackingField, value, "BlSystemProxyPacVisible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string InboundDisplay
	{
		get
		{
			return _003CInboundDisplay_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CInboundDisplay_003Ek__BackingField, value, "InboundDisplay");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string InboundLanDisplay
	{
		get
		{
			return _003CInboundLanDisplay_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CInboundLanDisplay_003Ek__BackingField, value, "InboundLanDisplay");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string RunningServerDisplay
	{
		get
		{
			return _003CRunningServerDisplay_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRunningServerDisplay_003Ek__BackingField, value, "RunningServerDisplay");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string RunningServerToolTipText
	{
		get
		{
			return _003CRunningServerToolTipText_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRunningServerToolTipText_003Ek__BackingField, value, "RunningServerToolTipText");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string RunningInfoDisplay
	{
		get
		{
			return _003CRunningInfoDisplay_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRunningInfoDisplay_003Ek__BackingField, value, "RunningInfoDisplay");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SpeedProxyDisplay
	{
		get
		{
			return _003CSpeedProxyDisplay_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSpeedProxyDisplay_003Ek__BackingField, value, "SpeedProxyDisplay");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SpeedDirectDisplay
	{
		get
		{
			return _003CSpeedDirectDisplay_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSpeedDirectDisplay_003Ek__BackingField, value, "SpeedDirectDisplay");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableTun
	{
		get
		{
			return _003CEnableTun_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableTun_003Ek__BackingField, value, "EnableTun");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlIsNonWindows
	{
		get
		{
			return _003CBlIsNonWindows_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlIsNonWindows_003Ek__BackingField, value, "BlIsNonWindows");
		}
	}

	public StatusBarViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		SelectedRouting = new RoutingItem();
		SelectedServer = new ComboItem();
		SelectedBypassProfile = new ComboItem();
		RunningServerToolTipText = GetRunningServerToolTipText("-");
		BlSystemProxyPacVisible = Utils.IsWindows();
		BlIsNonWindows = Utils.IsNonWindows();
		if (MyReactiveObject._config.TunModeItem.EnableTun && AllowEnableTun())
		{
			EnableTun = true;
		}
		else
		{
			MyReactiveObject._config.TunModeItem.EnableTun = (EnableTun = false);
		}
		(from y in this.WhenAnyValue((StatusBarViewModel x) => x.SelectedRouting)
			where y != null && !y.Remarks.IsNullOrEmpty()
			select y).SubscribeAsync(async delegate
		{
			await RoutingSelectedChangedAsync();
		});
		(from y in this.WhenAnyValue((StatusBarViewModel x) => x.SelectedServer)
			where y != null && !y.Text.IsNullOrEmpty()
			select y).Subscribe(delegate
		{
			ServerSelectedChanged();
		});
		(from y in this.WhenAnyValue((StatusBarViewModel x) => x.SelectedBypassProfile)
			where y != null && !y.ID.IsNullOrEmpty()
			select y).Subscribe(delegate
		{
			BypassProfileSelectedChanged();
		});
		SystemProxySelected = (int)MyReactiveObject._config.SystemProxyItem.SysProxyType;
		(from y in this.WhenAnyValue((StatusBarViewModel x) => x.SystemProxySelected)
			where y >= 0
			select y).SubscribeAsync(async delegate
		{
			await DoSystemProxySelected();
		});
		this.WhenAnyValue((StatusBarViewModel x) => x.EnableTun).SubscribeAsync(async delegate
		{
			await DoEnableTun();
		});
		CopyProxyCmdToClipboardCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await CopyProxyCmdToClipboard();
		});
		NotifyLeftClickCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			ShowHideWindowRequested.Publish(null);
			await Task.CompletedTask;
		});
		ShowWindowCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			ShowHideWindowRequested.Publish(true);
			await Task.CompletedTask;
		});
		HideWindowCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			ShowHideWindowRequested.Publish(false);
			await Task.CompletedTask;
		});
		AddServerViaClipboardCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerViaClipboard();
		});
		AddServerViaScanCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerViaScan();
		});
		SubUpdateCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await UpdateSubscriptionProcess(blProxy: false);
		});
		SubUpdateViaProxyCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await UpdateSubscriptionProcess(blProxy: true);
		});
		SystemProxyClearCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SetListenerType(ESysProxyType.ForcedClear);
		});
		SystemProxySetCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SetListenerType(ESysProxyType.ForcedChange);
		});
		SystemProxyNothingCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SetListenerType(ESysProxyType.Unchanged);
		});
		SystemProxyPacCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SetListenerType(ESysProxyType.Pac);
		});
		AppEvents.DispatcherStatisticsRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate(ServerSpeedItem result)
		{
			await UpdateStatistics(result);
		});
		AppEvents.SysProxyChangeRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate(ESysProxyType result)
		{
			await SetListenerType(result);
		});
		Init();
	}

	private async Task Init()
	{
		await ConfigHandler.InitBuiltinRouting(MyReactiveObject._config);
		await RefreshRoutingsMenu();
		await InboundDisplayStatus();
		await RefreshBypassProfiles();
		await ChangeSystemProxyAsync(MyReactiveObject._config.SystemProxyItem.SysProxyType, blChange: false);
		BlRouting = true;
	}

	private async Task CopyProxyCmdToClipboard()
	{
		string value = (Utils.IsWindows() ? "set" : "export");
		string value2 = $"{"127.0.0.1"}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}";
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(12, 3, stringBuilder2);
		handler.AppendFormatted(value);
		handler.AppendLiteral(" http_proxy=");
		handler.AppendFormatted("http://");
		handler.AppendFormatted(value2);
		stringBuilder3.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder4 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(13, 3, stringBuilder2);
		handler.AppendFormatted(value);
		handler.AppendLiteral(" https_proxy=");
		handler.AppendFormatted("http://");
		handler.AppendFormatted(value2);
		stringBuilder4.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder5 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(11, 3, stringBuilder2);
		handler.AppendFormatted(value);
		handler.AppendLiteral(" all_proxy=");
		handler.AppendFormatted("socks5://");
		handler.AppendFormatted(value2);
		stringBuilder5.AppendLine(ref handler);
		stringBuilder.AppendLine("");
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder6 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(12, 3, stringBuilder2);
		handler.AppendFormatted(value);
		handler.AppendLiteral(" HTTP_PROXY=");
		handler.AppendFormatted("http://");
		handler.AppendFormatted(value2);
		stringBuilder6.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder7 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(13, 3, stringBuilder2);
		handler.AppendFormatted(value);
		handler.AppendLiteral(" HTTPS_PROXY=");
		handler.AppendFormatted("http://");
		handler.AppendFormatted(value2);
		stringBuilder7.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder8 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(11, 3, stringBuilder2);
		handler.AppendFormatted(value);
		handler.AppendLiteral(" ALL_PROXY=");
		handler.AppendFormatted("socks5://");
		handler.AppendFormatted(value2);
		stringBuilder8.AppendLine(ref handler);
		await SetClipboardDataInteraction.HandleSafe(stringBuilder.ToString(), default(RxVoid), "CopyProxyCmdToClipboard", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/StatusBarViewModel.cs", 255);
	}

	private async Task AddServerViaClipboard()
	{
		AddServerViaClipboardRequested.Publish();
		await Task.Delay(1000);
	}

	private async Task AddServerViaScan()
	{
		AddServerViaScanRequested.Publish();
		await Task.Delay(1000);
	}

	private async Task UpdateSubscriptionProcess(bool blProxy)
	{
		SubscriptionsUpdateRequested.Publish(blProxy);
		await Task.Delay(1000);
	}

	public async Task RefreshServersBiz()
	{
		await RefreshServersMenu();
		ProfileItem profileItem = await ConfigHandler.GetDefaultServer(MyReactiveObject._config);
		if (profileItem != null)
		{
			RunningServerDisplay = profileItem.GetSummary();
			RunningServerToolTipText = GetRunningServerToolTipText(RunningServerDisplay);
		}
		else
		{
			RunningServerDisplay = ResUI.CheckServerSettings;
			RunningServerToolTipText = GetRunningServerToolTipText(RunningServerDisplay);
		}
		await RefreshBypassProfiles();
	}

	private string GetRunningServerToolTipText(string serverInfo)
	{
		if (!Utils.IsLinux())
		{
			return serverInfo;
		}
		return "v2rayN";
	}

	private async Task RefreshServersMenu()
	{
		List<ProfileItemModel> list = await AppManager.Instance.ProfileModels(MyReactiveObject._config.SubIndexId, "");
		if (list?.Count > MyReactiveObject._config.GuiItem.TrayMenuServersLimit)
		{
			BlServers = false;
			return;
		}
		List<ComboItem> list2 = list.Select((ProfileItemModel it) => new ComboItem
		{
			ID = it.IndexId,
			Text = it.GetSummary()
		}).ToList();
		BlServers = true;
		Servers.ReplaceRange(list2);
		SelectedServer = list2.FirstOrDefault((ComboItem it) => it.ID == MyReactiveObject._config.IndexId) ?? new ComboItem();
	}

	private void ServerSelectedChanged()
	{
		if (SelectedServer != null && !SelectedServer.ID.IsNullOrEmpty())
		{
			SetDefaultServerRequested.Publish(SelectedServer.ID);
		}
	}

	private async Task RefreshBypassProfiles()
	{
		ProfileItem profileItem = await ConfigHandler.GetDefaultServer(MyReactiveObject._config);
		if (profileItem == null)
		{
			_refreshingBypassProfile = true;
			BypassProfiles.ReplaceRange(new global::_003C_003Ez__ReadOnlySingleElementList<ComboItem>(new ComboItem
			{
				ID = "builtin:direct:v1",
				Text = "Direct"
			}));
			SelectedBypassProfile = BypassProfiles.First();
			_refreshingBypassProfile = false;
			return;
		}
		List<ComboItem> list = BypassProfileManager.Instance.GetCompatibleProfiles(profileItem).ToList();
		string preferred = BypassProfileManager.Instance.GetPreferredProfileId(profileItem.IndexId);
		ComboItem comboItem = list.FirstOrDefault((ComboItem it) => it.ID == preferred);
		if (comboItem == null)
		{
			comboItem = new ComboItem
			{
				ID = preferred,
				Text = "Unavailable · " + BypassProfileManager.GetDisplayName(preferred)
			};
			list.Add(comboItem);
		}
		_refreshingBypassProfile = true;
		BypassProfiles.ReplaceRange(list);
		SelectedBypassProfile = comboItem;
		_refreshingBypassProfile = false;
	}

	private void BypassProfileSelectedChanged()
	{
		if (_refreshingBypassProfile)
		{
			return;
		}
		ComboItem selectedBypassProfile = SelectedBypassProfile;
		if (selectedBypassProfile != null && !selectedBypassProfile.ID.IsNullOrEmpty())
		{
			string indexId = MyReactiveObject._config.IndexId;
			if (!indexId.IsNullOrEmpty())
			{
				BypassProfileManager.Instance.SetPreferredProfileId(indexId, SelectedBypassProfile.ID);
				RunningInfoDisplay = "Bypass: " + SelectedBypassProfile.Text + " (applies on next connection)";
			}
		}
	}

	public async Task<AvailabilityCheckResult?> TestServerAvailability()
	{
		ProfileItem item = await ConfigHandler.GetDefaultServer(MyReactiveObject._config);
		if (item == null)
		{
			return null;
		}
		await TestServerAvailabilitySub(ResUI.Speedtesting);
		AvailabilityCheckResult result = await Task.Run((Func<Task<AvailabilityCheckResult>?>)ConnectionHandler.RunAvailabilityCheck);
		string text = string.Format(ResUI.TestMeOutput, result.Time, result.Ip);
		string validIp = result.GetValidIp();
		if (validIp.IsNotEmpty())
		{
			ProfileExManager.Instance.SetTestIpInfo(item.IndexId, validIp);
		}
		if (result.Time > 0)
		{
			ProfileExManager.Instance.SetTestDelay(item.IndexId, result.Time);
		}
		NoticeManager.Instance.SendMessageEx(text);
		await TestServerAvailabilitySub(text);
		return result;
	}

	private async Task TestServerAvailabilitySub(string msg)
	{
		RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
		{
			TestServerAvailabilityResult(msg);
		});
		await Task.CompletedTask;
	}

	public async Task TestServerAvailabilityResult(string msg)
	{
		RunningInfoDisplay = msg;
		await Task.CompletedTask;
	}

	private async Task SetListenerType(ESysProxyType type)
	{
		if (MyReactiveObject._config.SystemProxyItem.SysProxyType != type)
		{
			MyReactiveObject._config.SystemProxyItem.SysProxyType = type;
			await ChangeSystemProxyAsync(type, blChange: true);
			NoticeManager.Instance.SendMessageEx($"{ResUI.TipChangeSystemProxy} - {MyReactiveObject._config.SystemProxyItem.SysProxyType}");
			SystemProxySelected = (int)MyReactiveObject._config.SystemProxyItem.SysProxyType;
			await ConfigHandler.SaveConfig(MyReactiveObject._config);
		}
	}

	public async Task ChangeSystemProxyAsync(ESysProxyType type, bool blChange)
	{
		await SysProxyHandler.UpdateSysProxy(MyReactiveObject._config, forceDisable: false);
		BlSystemProxyClear = type == ESysProxyType.ForcedClear;
		BlSystemProxySet = type == ESysProxyType.ForcedChange;
		BlSystemProxyNothing = type == ESysProxyType.Unchanged;
		BlSystemProxyPac = type == ESysProxyType.Pac;
		if (blChange)
		{
			await DispatcherRefreshIconInteraction.HandleSafe(RxVoid.Default, default(RxVoid), "ChangeSystemProxyAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/StatusBarViewModel.cs", 451);
		}
	}

	public async Task RefreshRoutingsMenu()
	{
		List<RoutingItem> list = await AppManager.Instance.RoutingItems();
		RoutingItems.ReplaceRange(list);
		SelectedRouting = list.FirstOrDefault((RoutingItem t) => t.IsActive);
	}

	private async Task RoutingSelectedChangedAsync()
	{
		if (SelectedRouting != null)
		{
			RoutingItem routingItem = await AppManager.Instance.GetRoutingItem(SelectedRouting?.Id);
			if (routingItem != null && await ConfigHandler.SetDefaultRouting(MyReactiveObject._config, routingItem) == 0)
			{
				NoticeManager.Instance.SendMessageEx(ResUI.TipChangeRouting);
				ReloadRequested.Publish();
				await DispatcherRefreshIconInteraction.HandleSafe(RxVoid.Default, default(RxVoid), "RoutingSelectedChangedAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/StatusBarViewModel.cs", 481);
			}
		}
	}

	private async Task DoSystemProxySelected()
	{
		if (MyReactiveObject._config.SystemProxyItem.SysProxyType != (ESysProxyType)SystemProxySelected)
		{
			await SetListenerType((ESysProxyType)SystemProxySelected);
		}
	}

	private async Task DoEnableTun()
	{
		if (MyReactiveObject._config.TunModeItem.EnableTun == EnableTun)
		{
			return;
		}
		MyReactiveObject._config.TunModeItem.EnableTun = EnableTun;
		if (EnableTun && !AllowEnableTun())
		{
			if (Utils.IsWindows())
			{
				MyReactiveObject._config.TunModeItem.EnableTun = false;
				await AppManager.Instance.RebootAsAdmin();
				return;
			}
			if ((await PasswordInputInteraction.HandleSafe(RxVoid.Default, null, "DoEnableTun", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/StatusBarViewModel.cs", 514)).IsNullOrEmpty())
			{
				MyReactiveObject._config.TunModeItem.EnableTun = false;
				return;
			}
		}
		await ConfigHandler.SaveConfig(MyReactiveObject._config);
		ReloadRequested.Publish();
	}

	private bool AllowEnableTun()
	{
		if (Utils.IsWindows())
		{
			return Utils.IsAdministrator();
		}
		if (Utils.IsLinux())
		{
			return AppManager.Instance.LinuxSudoPwd.IsNotEmpty();
		}
		if (Utils.IsMacOS())
		{
			return AppManager.Instance.LinuxSudoPwd.IsNotEmpty();
		}
		return false;
	}

	public async Task InboundDisplayStatus()
	{
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 2, stringBuilder2);
		handler.AppendLiteral("[");
		handler.AppendFormatted(EInboundProtocol.mixed);
		handler.AppendLiteral(":");
		handler.AppendFormatted(AppManager.Instance.GetLocalPort(EInboundProtocol.socks));
		stringBuilder3.Append(ref handler);
		if (MyReactiveObject._config.Inbound.First().SecondLocalPortEnabled)
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder2);
			handler.AppendLiteral(",");
			handler.AppendFormatted(AppManager.Instance.GetLocalPort(EInboundProtocol.socks2));
			stringBuilder4.Append(ref handler);
		}
		stringBuilder.Append(']');
		InboundDisplay = $"{ResUI.LabLocal}:{stringBuilder}";
		if (MyReactiveObject._config.Inbound.First().AllowLANConn)
		{
			string text = (MyReactiveObject._config.Inbound.First().NewPort4LAN ? $"[{6}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks3)}]" : $"[{6}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}]");
			InboundLanDisplay = ResUI.LabLAN + ":" + text;
		}
		else
		{
			InboundLanDisplay = ResUI.LabLAN + ":none";
		}
		await Task.CompletedTask;
	}

	public async Task UpdateStatistics(ServerSpeedItem update)
	{
		if (!MyReactiveObject._config.GuiItem.DisplayRealTimeSpeed)
		{
			return;
		}
		try
		{
			if (AppManager.Instance.IsRunningCore(ECoreType.sing_box))
			{
				SpeedProxyDisplay = string.Format(ResUI.SpeedDisplayText, EInboundProtocol.mixed, Utils.HumanFy(update.ProxyUp), Utils.HumanFy(update.ProxyDown));
				SpeedDirectDisplay = string.Empty;
			}
			else
			{
				SpeedProxyDisplay = string.Format(ResUI.SpeedDisplayText, "proxy", Utils.HumanFy(update.ProxyUp), Utils.HumanFy(update.ProxyDown));
				SpeedDirectDisplay = string.Format(ResUI.SpeedDisplayText, "direct", Utils.HumanFy(update.DirectUp), Utils.HumanFy(update.DirectDown));
			}
		}
		catch
		{
		}
		await Task.CompletedTask;
	}
}
