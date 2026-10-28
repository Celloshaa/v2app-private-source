using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.Primitives.Extensions;
using ReactiveUI.Primitives.Signals;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Events;
using ServiceLib.Handler;
using ServiceLib.Handler.Builder;
using ServiceLib.Handler.SysProxy;
using ServiceLib.Manager;
using ServiceLib.Models.CoreConfigs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;
using ServiceLib.Services;

namespace ServiceLib.ViewModels;

public class MainWindowViewModel : MyReactiveObject
{
	private readonly SemaphoreSlim _refreshServersSemaphore = new SemaphoreSlim(1, 1);

	private bool _hasNextReloadJob;

	private readonly SemaphoreSlim _reloadSemaphore = new SemaphoreSlim(1, 1);

	[CompilerGenerated]
	private bool _003CBlReloadEnabled_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CShowClashUI_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CTabMainSelectedIndex_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlIsWindows_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlNewUpdate_003Ek__BackingField;

	[CompilerGenerated]
	private EGirdOrientation _003CMainGirdOrientation_003Ek__BackingField;

	public Interaction<RxVoid, string?> ReadTextFromClipboardInteraction { get; } = new Interaction<RxVoid, string>();

	public Interaction<RxVoid, byte[]?> ScanScreenInteraction { get; } = new Interaction<RxVoid, byte[]>();

	public Interaction<RxVoid, string?> BrowseImageFileInteraction { get; } = new Interaction<RxVoid, string>();

	public Interaction<bool?, RxVoid> ShowHideWindowInteraction { get; } = new Interaction<bool?, RxVoid>();

	public bool DesignMode { get; set; }

	public ProfilesViewModel ProfilesViewModel { get; } = new ProfilesViewModel();

	public MsgViewModel MsgViewModel { get; } = new MsgViewModel();

	public ClashProxiesViewModel ClashProxiesViewModel { get; } = new ClashProxiesViewModel();

	public ClashConnectionsViewModel ClashConnectionsViewModel { get; } = new ClashConnectionsViewModel();

	public CheckUpdateViewModel CheckUpdateViewModel { get; } = new CheckUpdateViewModel();

	public BackupAndRestoreViewModel BackupAndRestoreViewModel { get; } = new BackupAndRestoreViewModel();

	public StatusBarViewModel StatusBarViewModel { get; } = ServiceLib.ViewModels.StatusBarViewModel.Instance;

	public ReactiveCommand<RxVoid, RxVoid> AddVmessServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddVlessServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddShadowsocksServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddSocksServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddHttpServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddTrojanServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddHysteria2ServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddTuicServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddWireguardServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddAnytlsServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddNaiveServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddMasqueServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddSlipNetServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddCustomServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddCustomOutboundServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddPolicyGroupServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddProxyChainServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddServerViaClipboardCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddServerViaScanCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> AddServerViaImageCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubSettingCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubUpdateCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubUpdateViaProxyCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubGroupUpdateCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubGroupUpdateViaProxyCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> OptionSettingCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RoutingSettingCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> DNSSettingCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> FullConfigTemplateCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> GlobalHotkeySettingCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RebootAsAdminCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ClearServerStatisticsCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> OpenTheFileLocationCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RegionalPresetDefaultCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RegionalPresetRussiaCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RegionalPresetIranCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ReloadCmd { get; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlReloadEnabled
	{
		get
		{
			return _003CBlReloadEnabled_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlReloadEnabled_003Ek__BackingField, value, "BlReloadEnabled");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ShowClashUI
	{
		get
		{
			return _003CShowClashUI_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CShowClashUI_003Ek__BackingField, value, "ShowClashUI");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int TabMainSelectedIndex
	{
		get
		{
			return _003CTabMainSelectedIndex_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTabMainSelectedIndex_003Ek__BackingField, value, "TabMainSelectedIndex");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlIsWindows
	{
		get
		{
			return _003CBlIsWindows_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlIsWindows_003Ek__BackingField, value, "BlIsWindows");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlNewUpdate
	{
		get
		{
			return _003CBlNewUpdate_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlNewUpdate_003Ek__BackingField, value, "BlNewUpdate");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public EGirdOrientation MainGirdOrientation
	{
		get
		{
			return _003CMainGirdOrientation_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMainGirdOrientation_003Ek__BackingField, value, "MainGirdOrientation");
		}
	}

	public MainWindowViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		BlIsWindows = Utils.IsWindows();
		MainGirdOrientation = MyReactiveObject._config.UiItem.MainGirdOrientation;
		AddVmessServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.VMess);
		});
		AddVlessServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.VLESS);
		});
		AddShadowsocksServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.Shadowsocks);
		});
		AddSocksServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.SOCKS);
		});
		AddHttpServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.HTTP);
		});
		AddTrojanServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.Trojan);
		});
		AddHysteria2ServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.Hysteria2);
		});
		AddTuicServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.TUIC);
		});
		AddWireguardServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.WireGuard);
		});
		AddAnytlsServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.Anytls);
		});
		AddNaiveServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.Naive);
		});
		AddMasqueServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.MASQUE);
		});
		AddSlipNetServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.SlipNet);
		});
		AddCustomServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.Custom);
		});
		AddCustomOutboundServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.Outbound);
		});
		AddPolicyGroupServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.PolicyGroup);
		});
		AddProxyChainServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerAsync(EConfigType.ProxyChain);
		});
		AddServerViaClipboardCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerViaClipboardAsync(null);
		});
		AddServerViaScanCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerViaScanAsync();
		});
		AddServerViaImageCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddServerViaImageAsync();
		});
		SubSettingCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SubSettingAsync();
		});
		SubUpdateCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await UpdateSubscriptionProcess("", blProxy: false);
		});
		SubUpdateViaProxyCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await UpdateSubscriptionProcess("", blProxy: true);
		});
		SubGroupUpdateCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await UpdateSubscriptionProcess(MyReactiveObject._config.SubIndexId, blProxy: false);
		});
		SubGroupUpdateViaProxyCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await UpdateSubscriptionProcess(MyReactiveObject._config.SubIndexId, blProxy: true);
		});
		OptionSettingCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await OptionSettingAsync();
		});
		RoutingSettingCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RoutingSettingAsync();
		});
		DNSSettingCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await DNSSettingAsync();
		});
		FullConfigTemplateCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await FullConfigTemplateAsync();
		});
		GlobalHotkeySettingCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			GlobalHotkeySettingViewModel vm = new GlobalHotkeySettingViewModel();
			if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
			{
				NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			}
		});
		RebootAsAdminCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AppManager.Instance.RebootAsAdmin();
		});
		ClearServerStatisticsCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ClearServerStatistics();
		});
		OpenTheFileLocationCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await OpenTheFileLocation();
		});
		ReloadCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await Reload();
		});
		RegionalPresetDefaultCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ApplyRegionalPreset(EPresetType.Default);
		});
		RegionalPresetRussiaCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ApplyRegionalPreset(EPresetType.Russia);
		});
		RegionalPresetIranCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ApplyRegionalPreset(EPresetType.Iran);
		});
		AppEvents.AddServerViaClipboardRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate
		{
			await AddServerViaClipboardAsync(null);
		});
		AppEvents.HasUpdateNotified.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(delegate(bool bl)
		{
			BlNewUpdate = bl;
		});
		ProfilesViewModel.RefreshServersRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate
		{
			await RefreshServersDispatcherAsync();
		});
		foreach (IObservable<RxVoid> item in new List<IObservable<RxVoid>>
		{
			ProfilesViewModel.ReloadRequested.AsObservable(),
			StatusBarViewModel.ReloadRequested.AsObservable(),
			CheckUpdateViewModel.ReloadRequested.AsObservable()
		})
		{
			item.ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate
			{
				await Reload();
			});
		}
		StatusBarViewModel.AddServerViaScanRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate
		{
			await AddServerViaScanAsync();
		});
		StatusBarViewModel.AddServerViaClipboardRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate
		{
			await AddServerViaClipboardAsync(null);
		});
		StatusBarViewModel.ShowHideWindowRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate(bool? blShow)
		{
			await ShowHideWindowInteraction.HandleSafe(blShow, default(RxVoid), ".ctor", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/MainWindowViewModel.cs", 313);
		});
		StatusBarViewModel.SetDefaultServerRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate(string indexId)
		{
			await ProfilesViewModel.SetDefaultServer(indexId);
		});
		StatusBarViewModel.SubscriptionsUpdateRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).SubscribeAsync(async delegate(bool blProxy)
		{
			await UpdateSubscriptionProcess("", blProxy);
		});
		Init();
	}

	private async Task Init()
	{
		AppManager.Instance.ShowInTaskbar = true;
		if (!DesignMode)
		{
			await ConfigHandler.InitBuiltinDNS(MyReactiveObject._config);
			await ConfigHandler.InitBuiltinFullConfigTemplate(MyReactiveObject._config);
			await ProfileExManager.Instance.Init();
			await CoreManager.Instance.Init(MyReactiveObject._config, UpdateHandler);
			await CertPemManager.Instance.Init(MyReactiveObject._config);
			TaskManager.Instance.RegUpdateTask(MyReactiveObject._config, UpdateTaskHandler);
			if (MyReactiveObject._config.GuiItem.EnableStatistics || MyReactiveObject._config.GuiItem.DisplayRealTimeSpeed)
			{
				await StatisticsManager.Instance.Init(MyReactiveObject._config, UpdateStatisticsHandler);
			}
			await RefreshServersDispatcherAsync();
			await Reload();
		}
	}

	private async Task UpdateHandler(bool notify, string msg)
	{
		NoticeManager.Instance.SendMessage(msg);
		if (notify)
		{
			NoticeManager.Instance.Enqueue(msg);
		}
		await Task.CompletedTask;
	}

	private async Task UpdateTaskHandler(bool success, string msg)
	{
		NoticeManager.Instance.SendMessageEx(msg);
		if (!success)
		{
			return;
		}
		string indexIdOld = MyReactiveObject._config.IndexId;
		await RefreshServersDispatcherAsync();
		if (indexIdOld != MyReactiveObject._config.IndexId || MyReactiveObject._config.SubIndexId.IsNullOrEmpty())
		{
			await Reload();
		}
		else
		{
			ProfileItem profileItem = await AppManager.Instance.GetProfileItem(MyReactiveObject._config.IndexId);
			if (profileItem != null && profileItem.Subid == MyReactiveObject._config.SubIndexId)
			{
				await Reload();
			}
		}
		if (MyReactiveObject._config.UiItem.EnableAutoAdjustMainLvColWidth)
		{
			await ProfilesViewModel.AdjustMainLvColWidth();
		}
	}

	private async Task UpdateStatisticsHandler(ServerSpeedItem update)
	{
		if (AppManager.Instance.ShowInTaskbar)
		{
			AppEvents.DispatcherStatisticsRequested.Publish(update);
			await Task.CompletedTask;
		}
	}

	private async Task RefreshServers()
	{
		await ProfilesViewModel.RefreshServersBiz();
		await StatusBarViewModel.RefreshServersBiz();
	}

	private async Task RefreshServersDispatcherAsync()
	{
		await _refreshServersSemaphore.WaitAsync();
		try
		{
			await Signal.FromAsync((Func<Task<RxVoid>>)async delegate
			{
				await RefreshServers();
				return RxVoid.Default;
			}).SubscribeOn(RxSchedulers.MainThreadScheduler).ToTask();
		}
		finally
		{
			_refreshServersSemaphore.Release();
		}
	}

	private async Task RefreshSubscriptions()
	{
		await Signal.FromAsync((Func<Task<RxVoid>>)async delegate
		{
			await ProfilesViewModel.RefreshSubscriptions();
			return RxVoid.Default;
		}).SubscribeOn(RxSchedulers.MainThreadScheduler).ToTask();
	}

	public async Task AddServerAsync(EConfigType eConfigType)
	{
		ProfileItem item = new ProfileItem
		{
			Subid = MyReactiveObject._config.SubIndexId,
			ConfigType = eConfigType,
			IsSub = false
		};
		new bool?(false);
		bool? flag;
		if (eConfigType == EConfigType.SlipNet)
		{
			SlipNetViewModel vm = new SlipNetViewModel(item);
			flag = await AppManager.Instance.WindowDialog.ShowDialogAsync(vm);
		}
		else if ((eConfigType == EConfigType.Custom || eConfigType == EConfigType.Outbound) ? true : false)
		{
			AddServer2ViewModel vm2 = new AddServer2ViewModel(item);
			flag = await AppManager.Instance.WindowDialog.ShowDialogAsync(vm2);
		}
		else if (eConfigType.IsGroupType())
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
			await RefreshServersDispatcherAsync();
			if (item.IndexId == MyReactiveObject._config.IndexId)
			{
				await Reload();
			}
		}
	}

	public async Task AddServerViaClipboardAsync(string? clipboardData)
	{
		string strData = clipboardData;
		if (clipboardData == null)
		{
			string text = await ReadTextFromClipboardInteraction.HandleSafe(RxVoid.Default, null, "AddServerViaClipboardAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/MainWindowViewModel.cs", 504);
			if (text.IsNullOrEmpty())
			{
				NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
				return;
			}
			strData = text;
		}
		int ret = await ConfigHandler.AddBatchServers(MyReactiveObject._config, strData, MyReactiveObject._config.SubIndexId, isSub: false);
		if (ret > 0)
		{
			await RefreshSubscriptions();
			await RefreshServersDispatcherAsync();
			NoticeManager.Instance.Enqueue(string.Format(ResUI.SuccessfullyImportedServerViaClipboard, ret));
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
		}
	}

	public async Task AddServerViaScanAsync()
	{
		await ScanScreenResult(await ScanScreenInteraction.HandleSafe(RxVoid.Default, null, "AddServerViaScanAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/MainWindowViewModel.cs", 527));
	}

	public async Task ScanScreenResult(byte[]? bytes)
	{
		string result = QRCodeUtils.ParseBarcode(bytes);
		await AddScanResultAsync(result);
	}

	public async Task AddServerViaImageAsync()
	{
		await ScanImageResult(await BrowseImageFileInteraction.HandleSafe(RxVoid.Default, null, "AddServerViaImageAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/MainWindowViewModel.cs", 539));
	}

	public async Task ScanImageResult(string fileName)
	{
		if (!fileName.IsNullOrEmpty())
		{
			string result = QRCodeUtils.ParseBarcode(fileName);
			await AddScanResultAsync(result);
		}
	}

	private async Task AddScanResultAsync(string? result)
	{
		if (result.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.NoValidQRcodeFound);
		}
		else if (await ConfigHandler.AddBatchServers(MyReactiveObject._config, result, MyReactiveObject._config.SubIndexId, isSub: false) > 0)
		{
			await RefreshSubscriptions();
			await RefreshServersDispatcherAsync();
			NoticeManager.Instance.Enqueue(ResUI.SuccessfullyImportedServerViaScan);
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
		}
	}

	private async Task SubSettingAsync()
	{
		SubSettingViewModel vm = new SubSettingViewModel();
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			await RefreshSubscriptions();
		}
	}

	public async Task UpdateSubscriptionProcess(string subId, bool blProxy)
	{
		await Task.Run(async delegate
		{
			await SubscriptionHandler.UpdateProcess(MyReactiveObject._config, subId, blProxy, UpdateTaskHandler);
		});
	}

	private async Task OptionSettingAsync()
	{
		OptionSettingViewModel vm = new OptionSettingViewModel();
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			MainGirdOrientation = MyReactiveObject._config.UiItem.MainGirdOrientation;
			RxSchedulers.MainThreadScheduler.Schedule((Action)async delegate
			{
				await StatusBarViewModel.InboundDisplayStatus();
			});
			await Reload();
		}
	}

	private async Task RoutingSettingAsync()
	{
		RoutingSettingViewModel vm = new RoutingSettingViewModel();
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			await ConfigHandler.InitBuiltinRouting(MyReactiveObject._config);
			RxSchedulers.MainThreadScheduler.Schedule((Action)async delegate
			{
				await StatusBarViewModel.RefreshRoutingsMenu();
			});
			await Reload();
		}
	}

	private async Task DNSSettingAsync()
	{
		DNSSettingViewModel vm = new DNSSettingViewModel();
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			await Reload();
		}
	}

	private async Task FullConfigTemplateAsync()
	{
		FullConfigTemplateViewModel vm = new FullConfigTemplateViewModel();
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			await Reload();
		}
	}

	private async Task ClearServerStatistics()
	{
		await StatisticsManager.Instance.ClearAllServerStatistics();
		await RefreshServersDispatcherAsync();
	}

	private async Task OpenTheFileLocation()
	{
		string text = Utils.StartupPath();
		if (Utils.IsWindows())
		{
			ProcUtils.ProcessStart(text);
		}
		else if (Utils.IsLinux())
		{
			ProcUtils.ProcessStart("xdg-open", text);
		}
		else if (Utils.IsMacOS())
		{
			ProcUtils.ProcessStart("open", text);
		}
		await Task.CompletedTask;
	}

	public async Task Reload()
	{
		if (!(await _reloadSemaphore.WaitAsync(0)))
		{
			_hasNextReloadJob = true;
			return;
		}
		if (DesignMode)
		{
			_reloadSemaphore.Release();
			return;
		}
		try
		{
			SetReloadEnabled(enabled: false);
			RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
			{
				if (TabMainSelectedIndex < 0)
				{
					TabMainSelectedIndex = 0;
				}
			});
			ProfileItem profileItem = await ConfigHandler.GetDefaultServer(MyReactiveObject._config);
			if (profileItem == null)
			{
				NoticeManager.Instance.Enqueue(ResUI.CheckServerSettings);
				return;
			}
			CoreConfigContextBuilderAllResult allResult = await CoreConfigContextBuilder.BuildAll(MyReactiveObject._config, profileItem);
			if (NoticeManager.Instance.NotifyValidatorResult(allResult.CombinedValidatorResult) && !allResult.Success)
			{
				return;
			}
			await Task.Run(async delegate
			{
				await LoadCore(allResult.MainResult.Context, allResult.PreSocksResult?.Context);
				await SysProxyHandler.UpdateSysProxy(MyReactiveObject._config, forceDisable: false);
				await Task.Delay(1000);
			});
			RxSchedulers.MainThreadScheduler.Schedule((Action)async delegate
			{
				AvailabilityCheckResult availabilityCheckResult = await StatusBarViewModel.TestServerAvailability();
				if (!(availabilityCheckResult == null) && !profileItem.IndexId.IsNullOrEmpty())
				{
					await ProfilesViewModel.SetSpeedTestResult(new SpeedTestResult
					{
						IndexId = profileItem.IndexId,
						IpInfo = availabilityCheckResult.Ip,
						Delay = ((availabilityCheckResult.Time > 0) ? availabilityCheckResult.Time.ToString() : null)
					});
				}
			});
			bool showClashUI = AppManager.Instance.IsRunningCore(ECoreType.sing_box);
			if (showClashUI)
			{
				await Signal.FromAsync((Func<Task<RxVoid>>)async delegate
				{
					await ClashProxiesViewModel.ProxiesReload();
					return RxVoid.Default;
				}).SubscribeOn(RxSchedulers.MainThreadScheduler).ToTask();
			}
			ReloadResult(showClashUI);
		}
		finally
		{
			SetReloadEnabled(enabled: true);
			_reloadSemaphore.Release();
			if (_hasNextReloadJob)
			{
				_hasNextReloadJob = false;
				await Reload();
			}
		}
	}

	private void ReloadResult(bool showClashUI)
	{
		RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
		{
			ShowClashUI = showClashUI;
			if (!showClashUI || TabMainSelectedIndex < 0)
			{
				TabMainSelectedIndex = 0;
			}
		});
	}

	private void SetReloadEnabled(bool enabled)
	{
		RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
		{
			BlReloadEnabled = enabled;
		});
	}

	private async Task LoadCore(CoreConfigContext? mainContext, CoreConfigContext? preContext)
	{
		await CoreManager.Instance.LoadCore(mainContext, preContext);
	}

	public async Task ApplyRegionalPreset(EPresetType type)
	{
		await ConfigHandler.ApplyRegionalPreset(MyReactiveObject._config, type);
		await ConfigHandler.InitRouting(MyReactiveObject._config);
		RxSchedulers.MainThreadScheduler.Schedule((Action)async delegate
		{
			await StatusBarViewModel.RefreshRoutingsMenu();
		});
		await ConfigHandler.SaveConfig(MyReactiveObject._config);
		await new UpdateService(MyReactiveObject._config, UpdateTaskHandler).UpdateGeoFileAll();
		await Reload();
	}
}
