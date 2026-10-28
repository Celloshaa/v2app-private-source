using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using MaterialDesignThemes.Wpf;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Events;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.CoreConfigs;
using ServiceLib.Resx;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;
using v2rayN.Manager;

namespace v2rayN.Views;

public class MainWindow : WindowBase<MainWindowViewModel>, IComponentConnector
{
	private static Config _config;

	private readonly SingleReplaceableDisposable _layoutBindingsDisposable = new SingleReplaceableDisposable();

	private CheckUpdateView? _checkUpdateView;

	private BackupAndRestoreView? _backupAndRestoreView;

	internal MenuItem menuAddServerViaClipboard;

	internal MenuItem menuAddServerViaScan;

	internal MenuItem menuAddServerViaImage;

	internal MenuItem menuAddCustomServer;

	internal MenuItem menuAddPolicyGroupServer;

	internal MenuItem menuAddProxyChainServer;

	internal MenuItem menuAddCustomOutboundServer;

	internal MenuItem menuAddVmessServer;

	internal MenuItem menuAddVlessServer;

	internal MenuItem menuAddShadowsocksServer;

	internal MenuItem menuAddTrojanServer;

	internal MenuItem menuAddHysteria2Server;

	internal MenuItem menuAddWireguardServer;

	internal MenuItem menuAddMasqueServer;

	internal MenuItem menuAddSlipNetServer;

	internal MenuItem menuAddSocksServer;

	internal MenuItem menuAddHttpServer;

	internal MenuItem menuAddTuicServer;

	internal MenuItem menuAddAnytlsServer;

	internal MenuItem menuAddNaiveServer;

	internal MenuItem menuSubSetting;

	internal MenuItem menuSubUpdate;

	internal MenuItem menuSubUpdateViaProxy;

	internal MenuItem menuSubGroupUpdate;

	internal MenuItem menuSubGroupUpdateViaProxy;

	internal MenuItem menuOptionSetting;

	internal MenuItem menuRoutingSetting;

	internal MenuItem menuDNSSetting;

	internal MenuItem menuFullConfigTemplate;

	internal MenuItem menuGlobalHotkeySetting;

	internal MenuItem menuRebootAsAdmin;

	internal MenuItem menuSettingsSetUWP;

	internal MenuItem menuClearServerStatistics;

	internal MenuItem menuRegionalPresetsDefault;

	internal MenuItem menuRegionalPresetsRussia;

	internal MenuItem menuRegionalPresetsIran;

	internal MenuItem menuBackupAndRestore;

	internal MenuItem menuOpenTheFileLocation;

	internal MenuItem menuHelp;

	internal MenuItem menuCheckUpdate;

	internal MenuItem menuReload;

	internal MenuItem menuPromotion;

	internal MenuItem menuClose;

	internal ContentControl pbTheme;

	internal Button btnNewUpdate;

	internal ContentControl contentStatusBarView;

	internal Grid gridMain;

	internal ContentControl tabProfiles;

	internal TabControl tabMain;

	internal TabItem tabMsgView;

	internal TabItem tabClashProxies;

	internal TabItem tabClashConnections;

	internal Grid gridMain1;

	internal ContentControl tabProfiles1;

	internal TabControl tabMain1;

	internal TabItem tabMsgView1;

	internal TabItem tabClashProxies1;

	internal TabItem tabClashConnections1;

	internal Grid gridMain2;

	internal TabControl tabMain2;

	internal TabItem tabProfiles2;

	internal TabItem tabMsgView2;

	internal TabItem tabClashProxies2;

	internal TabItem tabClashConnections2;

	internal Snackbar MainSnackbar;

	private bool _contentLoaded;

	public MainWindow()
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Expected O, but got Unknown
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Expected O, but got Unknown
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Expected O, but got Unknown
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Expected O, but got Unknown
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Expected O, but got Unknown
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Expected O, but got Unknown
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected O, but got Unknown
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Expected O, but got Unknown
		InitializeComponent();
		_config = AppManager.Instance.Config;
		ThreadPool.RegisterWaitForSingleObject(App.ProgramStarted, OnProgramStarted, null, -1, executeOnlyOnce: false);
		Application.Current.SessionEnding += new SessionEndingCancelEventHandler(Current_SessionEnding);
		((Window)this).Closing += MainWindow_Closing;
		((UIElement)this).PreviewKeyDown += new KeyEventHandler(MainWindow_PreviewKeyDown);
		menuSettingsSetUWP.Click += new RoutedEventHandler(MenuSettingsSetUWP_Click);
		menuPromotion.Click += new RoutedEventHandler(MenuPromotion_Click);
		menuClose.Click += new RoutedEventHandler(MenuClose_Click);
		menuCheckUpdate.Click += new RoutedEventHandler(MenuCheckUpdate_Click);
		((ButtonBase)btnNewUpdate).Click += new RoutedEventHandler(MenuCheckUpdate_Click);
		menuBackupAndRestore.Click += new RoutedEventHandler(MenuBackupAndRestore_Click);
		ContentControl val = pbTheme;
		if (val.Content == null)
		{
			object obj = (val.Content = new ThemeSettingView());
		}
		this.WhenActivated<MainWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddVmessServerCmd, (MainWindow v) => v.menuAddVmessServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddVlessServerCmd, (MainWindow v) => v.menuAddVlessServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddShadowsocksServerCmd, (MainWindow v) => v.menuAddShadowsocksServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddSocksServerCmd, (MainWindow v) => v.menuAddSocksServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddHttpServerCmd, (MainWindow v) => v.menuAddHttpServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddTrojanServerCmd, (MainWindow v) => v.menuAddTrojanServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddHysteria2ServerCmd, (MainWindow v) => v.menuAddHysteria2Server).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddTuicServerCmd, (MainWindow v) => v.menuAddTuicServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddWireguardServerCmd, (MainWindow v) => v.menuAddWireguardServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddAnytlsServerCmd, (MainWindow v) => v.menuAddAnytlsServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddNaiveServerCmd, (MainWindow v) => v.menuAddNaiveServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddMasqueServerCmd, (MainWindow v) => v.menuAddMasqueServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddSlipNetServerCmd, (MainWindow v) => v.menuAddSlipNetServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddCustomServerCmd, (MainWindow v) => v.menuAddCustomServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddCustomOutboundServerCmd, (MainWindow v) => v.menuAddCustomOutboundServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddPolicyGroupServerCmd, (MainWindow v) => v.menuAddPolicyGroupServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddProxyChainServerCmd, (MainWindow v) => v.menuAddProxyChainServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddServerViaClipboardCmd, (MainWindow v) => v.menuAddServerViaClipboard).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddServerViaScanCmd, (MainWindow v) => v.menuAddServerViaScan).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.AddServerViaImageCmd, (MainWindow v) => v.menuAddServerViaImage).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.SubSettingCmd, (MainWindow v) => v.menuSubSetting).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.SubUpdateCmd, (MainWindow v) => v.menuSubUpdate).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.SubUpdateViaProxyCmd, (MainWindow v) => v.menuSubUpdateViaProxy).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.SubGroupUpdateCmd, (MainWindow v) => v.menuSubGroupUpdate).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.SubGroupUpdateViaProxyCmd, (MainWindow v) => v.menuSubGroupUpdateViaProxy).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.OptionSettingCmd, (MainWindow v) => v.menuOptionSetting).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.RoutingSettingCmd, (MainWindow v) => v.menuRoutingSetting).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.DNSSettingCmd, (MainWindow v) => v.menuDNSSetting).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.FullConfigTemplateCmd, (MainWindow v) => v.menuFullConfigTemplate).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.GlobalHotkeySettingCmd, (MainWindow v) => v.menuGlobalHotkeySetting).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.RebootAsAdminCmd, (MainWindow v) => v.menuRebootAsAdmin).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.ClearServerStatisticsCmd, (MainWindow v) => v.menuClearServerStatistics).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.OpenTheFileLocationCmd, (MainWindow v) => v.menuOpenTheFileLocation).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.RegionalPresetDefaultCmd, (MainWindow v) => v.menuRegionalPresetsDefault).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.RegionalPresetRussiaCmd, (MainWindow v) => v.menuRegionalPresetsRussia).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.RegionalPresetIranCmd, (MainWindow v) => v.menuRegionalPresetsIran).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (MainWindowViewModel vm) => vm.ReloadCmd, (MainWindow v) => v.menuReload).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.BlReloadEnabled, (MainWindow v) => ((UIElement)v.menuReload).IsEnabled).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.BlNewUpdate, (MainWindow v) => ((UIElement)v.btnNewUpdate).Visibility).DisposeWith(disposables);
			_layoutBindingsDisposable.DisposeWith(disposables);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.MainGirdOrientation).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(UpdateLayout)
				.DisposeWith(disposables);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.StatusBarViewModel).Subscribe(delegate(StatusBarViewModel vm)
			{
				ViewHost.Show(contentStatusBarView, vm);
			}).DisposeWith(disposables);
			base.ViewModel.ReadTextFromClipboardInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, string?> interaction)
			{
				string clipboardData = WindowsUtils.GetClipboardData();
				interaction.SetOutput(clipboardData);
			}).DisposeWith(disposables);
			base.ViewModel.ScanScreenInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, byte[]?> interaction)
			{
				ShowHideWindow(false);
				Application current = Application.Current;
				Window val2 = ((current != null) ? current.MainWindow : null);
				if (val2 != null)
				{
					byte[] output = QRCodeWindowsUtils.CaptureScreen(val2);
					interaction.SetOutput(output);
				}
				ShowHideWindow(true);
			}).DisposeWith(disposables);
			base.ViewModel.BrowseImageFileInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, string?> interaction)
			{
				if (UI.OpenFileDialog(out string fileName, "PNG|*.png|All|*.*") != true)
				{
					interaction.SetOutput(null);
				}
				else
				{
					interaction.SetOutput(fileName);
				}
			}).DisposeWith(disposables);
			base.ViewModel.ShowHideWindowInteraction.RegisterHandler(delegate(IInteractionContext<bool?, RxVoid> interaction)
			{
				ShowHideWindow(interaction.Input);
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
			AppEvents.SendSnackMsgRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(async delegate(string content)
			{
				await DelegateSnackMsg(content);
			})
				.DisposeWith(disposables);
			AppEvents.AppExitRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(delegate
			{
				StorageUI();
			})
				.DisposeWith(disposables);
			AppEvents.ShutdownRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(Shutdown)
				.DisposeWith(disposables);
		});
		((Window)this).Title = Utils.GetVersion() + " - " + (Utils.IsAdministrator() ? ResUI.RunAsAdmin : ResUI.NotRunAsAdmin);
		if (_config.UiItem.AutoHideStartup)
		{
			((Window)this).WindowState = (WindowState)1;
		}
		if (!_config.GuiItem.EnableHWA)
		{
			RenderOptions.ProcessRenderMode = (RenderMode)1;
		}
		AddHelpMenuItem();
		WindowsManager.Instance.RegisterGlobalHotkey(_config, OnHotkeyHandler, null);
	}

	private void OnProgramStarted(object state, bool timeout)
	{
		Application current = Application.Current;
		if (current != null)
		{
			((DispatcherObject)current).Dispatcher.Invoke((Action)delegate
			{
				ShowHideWindow(true);
			});
		}
	}

	private async Task DelegateSnackMsg(string content)
	{
		MainSnackbar.MessageQueue?.Enqueue(content);
		await Task.CompletedTask;
	}

	private void OnHotkeyHandler(EGlobalHotkey e)
	{
		switch (e)
		{
		case EGlobalHotkey.ShowForm:
			ShowHideWindow(null);
			break;
		case EGlobalHotkey.SystemProxyClear:
		case EGlobalHotkey.SystemProxySet:
		case EGlobalHotkey.SystemProxyUnchanged:
		case EGlobalHotkey.SystemProxyPac:
			AppEvents.SysProxyChangeRequested.Publish((ESysProxyType)checked(e - 1));
			break;
		}
	}

	private void MainWindow_Closing(object? sender, CancelEventArgs e)
	{
		e.Cancel = true;
		ShowHideWindow(false);
	}

	private async void Current_SessionEnding(object sender, SessionEndingCancelEventArgs e)
	{
		Logging.SaveLog("Current_SessionEnding");
		StorageUI();
		await AppManager.Instance.AppExitAsync(needShutdown: false);
	}

	private void Shutdown(bool obj)
	{
		Application.Current.Shutdown();
	}

	private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Invalid comparison between Unknown and I4
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Invalid comparison between Unknown and I4
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Invalid comparison between Unknown and I4
		if (Keyboard.IsKeyDown((Key)118) || Keyboard.IsKeyDown((Key)119))
		{
			Key key = e.Key;
			if ((int)key != 62)
			{
				if ((int)key == 65 && !(Keyboard.FocusedElement is TextBox))
				{
					AddServerViaClipboardAsync().ContinueWith(delegate
					{
					});
				}
			}
			else
			{
				ScanScreenTaskAsync().ContinueWith(delegate
				{
				});
			}
		}
		else if ((int)e.Key == 94)
		{
			base.ViewModel?.Reload();
		}
	}

	private void MenuClose_Click(object sender, RoutedEventArgs e)
	{
		StorageUI();
		ShowHideWindow(false);
	}

	private void MenuPromotion_Click(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart($"{Utils.Base64Decode("aHR0cHM6Ly85LjIzNDQ1Ni54eXovYWJjLmh0bWw=")}?t={DateTime.Now.Ticks}");
	}

	private void MenuSettingsSetUWP_Click(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart(Utils.GetBinPath("EnableLoopback.exe"));
	}

	public async Task AddServerViaClipboardAsync()
	{
		string clipboardData = WindowsUtils.GetClipboardData();
		if (clipboardData.IsNotEmpty() && base.ViewModel != null)
		{
			await base.ViewModel.AddServerViaClipboardAsync(clipboardData);
		}
	}

	private async Task ScanScreenTaskAsync()
	{
		ShowHideWindow(false);
		Application current = Application.Current;
		Window val = ((current != null) ? current.MainWindow : null);
		if (val != null)
		{
			byte[] bytes = QRCodeWindowsUtils.CaptureScreen(val);
			await (base.ViewModel?.ScanScreenResult(bytes));
		}
		ShowHideWindow(true);
	}

	private void MenuCheckUpdate_Click(object sender, RoutedEventArgs e)
	{
		if (_checkUpdateView == null)
		{
			_checkUpdateView = new CheckUpdateView();
		}
		_checkUpdateView.ViewModel = base.ViewModel?.CheckUpdateViewModel;
		DialogHost.Show(_checkUpdateView, "RootDialog");
		AppEvents.HasUpdateNotified.Publish(value: false);
	}

	private void MenuBackupAndRestore_Click(object sender, RoutedEventArgs e)
	{
		if (_backupAndRestoreView == null)
		{
			_backupAndRestoreView = new BackupAndRestoreView();
		}
		_backupAndRestoreView.ViewModel = base.ViewModel?.BackupAndRestoreViewModel;
		DialogHost.Show(_backupAndRestoreView, "RootDialog");
	}

	public void ShowHideWindow(bool? blShow)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Invalid comparison between Unknown and I4
		bool flag = blShow ?? (!AppManager.Instance.ShowInTaskbar);
		if (flag)
		{
			if (this != null)
			{
				((Window)this).Show();
			}
			if (this != null && (int)((Window)this).WindowState == 1)
			{
				((Window)this).WindowState = (WindowState)0;
			}
			if (this != null)
			{
				((Window)this).Activate();
			}
			if (this != null)
			{
				((UIElement)this).Focus();
			}
		}
		else if (this != null)
		{
			((Window)this).Hide();
		}
		AppManager.Instance.ShowInTaskbar = flag;
	}

	protected override void OnLoaded(object? sender, RoutedEventArgs e)
	{
		base.OnLoaded(sender, e);
		if (_config.UiItem.AutoHideStartup)
		{
			ShowHideWindow(false);
		}
		RestoreUI();
	}

	private void RestoreUI()
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		if (_config.UiItem.MainGirdHeight1 > 0 && _config.UiItem.MainGirdHeight2 > 0)
		{
			if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Horizontal)
			{
				gridMain.ColumnDefinitions[0].Width = new GridLength((double)_config.UiItem.MainGirdHeight1, (GridUnitType)2);
				gridMain.ColumnDefinitions[2].Width = new GridLength((double)_config.UiItem.MainGirdHeight2, (GridUnitType)2);
			}
			else if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Vertical)
			{
				gridMain1.RowDefinitions[0].Height = new GridLength((double)_config.UiItem.MainGirdHeight1, (GridUnitType)2);
				gridMain1.RowDefinitions[2].Height = new GridLength((double)_config.UiItem.MainGirdHeight2, (GridUnitType)2);
			}
		}
	}

	private void StorageUI()
	{
		ConfigHandler.SaveWindowSizeItem(_config, ((object)this).GetType().Name, ((FrameworkElement)this).Width, ((FrameworkElement)this).Height);
		if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Horizontal)
		{
			ConfigHandler.SaveMainGirdHeight(_config, gridMain.ColumnDefinitions[0].ActualWidth, gridMain.ColumnDefinitions[2].ActualWidth);
		}
		else if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Vertical)
		{
			ConfigHandler.SaveMainGirdHeight(_config, gridMain1.RowDefinitions[0].ActualHeight, gridMain1.RowDefinitions[2].ActualHeight);
		}
	}

	private void UpdateLayout(EGirdOrientation orientation)
	{
		MultipleDisposable multipleDisposable = new MultipleDisposable();
		_layoutBindingsDisposable.Create(multipleDisposable);
		((UIElement)gridMain).Visibility = (Visibility)((orientation != EGirdOrientation.Horizontal) ? 2 : 0);
		((UIElement)gridMain1).Visibility = (Visibility)((orientation != EGirdOrientation.Vertical) ? 2 : 0);
		((UIElement)gridMain2).Visibility = (Visibility)((orientation != EGirdOrientation.Tab) ? 2 : 0);
		switch (orientation)
		{
		case EGirdOrientation.Horizontal:
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ProfilesViewModel).Subscribe(delegate(ProfilesViewModel vm)
			{
				ViewHost.Show(tabProfiles, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.MsgViewModel).Subscribe(delegate(MsgViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabMsgView, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ClashProxiesViewModel).Subscribe(delegate(ClashProxiesViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabClashProxies, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ClashConnectionsViewModel).Subscribe(delegate(ClashConnectionsViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabClashConnections, vm);
			}).DisposeWith(multipleDisposable);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.ShowClashUI, (MainWindow v) => ((UIElement)v.tabMsgView).Visibility).DisposeWith(multipleDisposable);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.ShowClashUI, (MainWindow v) => ((UIElement)v.tabClashProxies).Visibility).DisposeWith(multipleDisposable);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.ShowClashUI, (MainWindow v) => ((UIElement)v.tabClashConnections).Visibility).DisposeWith(multipleDisposable);
			this.Bind(base.ViewModel, (MainWindowViewModel vm) => vm.TabMainSelectedIndex, (MainWindow v) => ((Selector)v.tabMain).SelectedIndex).DisposeWith(multipleDisposable);
			break;
		case EGirdOrientation.Vertical:
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ProfilesViewModel).Subscribe(delegate(ProfilesViewModel vm)
			{
				ViewHost.Show(tabProfiles1, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.MsgViewModel).Subscribe(delegate(MsgViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabMsgView1, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ClashProxiesViewModel).Subscribe(delegate(ClashProxiesViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabClashProxies1, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ClashConnectionsViewModel).Subscribe(delegate(ClashConnectionsViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabClashConnections1, vm);
			}).DisposeWith(multipleDisposable);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.ShowClashUI, (MainWindow v) => ((UIElement)v.tabMsgView1).Visibility).DisposeWith(multipleDisposable);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.ShowClashUI, (MainWindow v) => ((UIElement)v.tabClashProxies1).Visibility).DisposeWith(multipleDisposable);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.ShowClashUI, (MainWindow v) => ((UIElement)v.tabClashConnections1).Visibility).DisposeWith(multipleDisposable);
			this.Bind(base.ViewModel, (MainWindowViewModel vm) => vm.TabMainSelectedIndex, (MainWindow v) => ((Selector)v.tabMain1).SelectedIndex).DisposeWith(multipleDisposable);
			break;
		default:
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ProfilesViewModel).Subscribe(delegate(ProfilesViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabProfiles2, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.MsgViewModel).Subscribe(delegate(MsgViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabMsgView2, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ClashProxiesViewModel).Subscribe(delegate(ClashProxiesViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabClashProxies2, vm);
			}).DisposeWith(multipleDisposable);
			this.WhenAnyValue((MainWindow v) => v.ViewModel.ClashConnectionsViewModel).Subscribe(delegate(ClashConnectionsViewModel vm)
			{
				ViewHost.Show((ContentControl)(object)tabClashConnections2, vm);
			}).DisposeWith(multipleDisposable);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.ShowClashUI, (MainWindow v) => ((UIElement)v.tabClashProxies2).Visibility).DisposeWith(multipleDisposable);
			this.OneWayBind(base.ViewModel, (MainWindowViewModel vm) => vm.ShowClashUI, (MainWindow v) => ((UIElement)v.tabClashConnections2).Visibility).DisposeWith(multipleDisposable);
			this.Bind(base.ViewModel, (MainWindowViewModel vm) => vm.TabMainSelectedIndex, (MainWindow v) => ((Selector)v.tabMain2).SelectedIndex).DisposeWith(multipleDisposable);
			break;
		}
		RestoreUI();
	}

	private void AddHelpMenuItem()
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Expected O, but got Unknown
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Expected O, but got Unknown
		foreach (CoreInfo item in CoreInfoManager.Instance.GetCoreInfo().Where(delegate(CoreInfo t)
		{
			ECoreType coreType = t.CoreType;
			return coreType != ECoreType.v2fly && coreType != ECoreType.hysteria;
		}))
		{
			MenuItem val = new MenuItem
			{
				Tag = item.Url.Replace("/releases", ""),
				Header = string.Format(ResUI.menuWebsiteItem, item.CoreType.ToString().Replace("_", " ")).UpperFirstChar()
			};
			val.Click += new RoutedEventHandler(MenuItem_Click);
			((ItemsControl)menuHelp).Items.Add((object)val);
		}
	}

	private void MenuItem_Click(object sender, RoutedEventArgs e)
	{
		MenuItem val = (MenuItem)((sender is MenuItem) ? sender : null);
		if (val != null)
		{
			ProcUtils.ProcessStart(((FrameworkElement)val).Tag.ToString());
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/mainwindow.xaml", UriKind.Relative);
			Application.LoadComponent((object)this, uri);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	internal Delegate _CreateDelegate(Type delegateType, string handler)
	{
		return Delegate.CreateDelegate(delegateType, this, handler);
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Expected O, but got Unknown
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Expected O, but got Unknown
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Expected O, but got Unknown
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Expected O, but got Unknown
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Expected O, but got Unknown
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Expected O, but got Unknown
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Expected O, but got Unknown
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Expected O, but got Unknown
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Expected O, but got Unknown
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Expected O, but got Unknown
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Expected O, but got Unknown
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Expected O, but got Unknown
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Expected O, but got Unknown
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Expected O, but got Unknown
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Expected O, but got Unknown
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Expected O, but got Unknown
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Expected O, but got Unknown
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Expected O, but got Unknown
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Expected O, but got Unknown
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Expected O, but got Unknown
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Expected O, but got Unknown
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Expected O, but got Unknown
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Expected O, but got Unknown
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Expected O, but got Unknown
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Expected O, but got Unknown
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Expected O, but got Unknown
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Expected O, but got Unknown
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Expected O, but got Unknown
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0289: Expected O, but got Unknown
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0296: Expected O, but got Unknown
		//IL_0299: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Expected O, but got Unknown
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Expected O, but got Unknown
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Expected O, but got Unknown
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Expected O, but got Unknown
		//IL_02cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Expected O, but got Unknown
		//IL_02da: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e4: Expected O, but got Unknown
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Expected O, but got Unknown
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Expected O, but got Unknown
		//IL_0301: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Expected O, but got Unknown
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Expected O, but got Unknown
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0325: Expected O, but got Unknown
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_0332: Expected O, but got Unknown
		//IL_0335: Unknown result type (might be due to invalid IL or missing references)
		//IL_033f: Expected O, but got Unknown
		//IL_0342: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Expected O, but got Unknown
		//IL_034f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0359: Expected O, but got Unknown
		//IL_035c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0366: Expected O, but got Unknown
		//IL_0369: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Expected O, but got Unknown
		//IL_0376: Unknown result type (might be due to invalid IL or missing references)
		//IL_0380: Expected O, but got Unknown
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Expected O, but got Unknown
		//IL_0390: Unknown result type (might be due to invalid IL or missing references)
		//IL_039a: Expected O, but got Unknown
		//IL_039d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a7: Expected O, but got Unknown
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b4: Expected O, but got Unknown
		//IL_03b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c1: Expected O, but got Unknown
		//IL_03c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ce: Expected O, but got Unknown
		//IL_03d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03db: Expected O, but got Unknown
		//IL_03de: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e8: Expected O, but got Unknown
		//IL_03eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f5: Expected O, but got Unknown
		//IL_03f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0402: Expected O, but got Unknown
		//IL_0405: Unknown result type (might be due to invalid IL or missing references)
		//IL_040f: Expected O, but got Unknown
		//IL_0412: Unknown result type (might be due to invalid IL or missing references)
		//IL_041c: Expected O, but got Unknown
		//IL_041f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0429: Expected O, but got Unknown
		//IL_042c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0436: Expected O, but got Unknown
		//IL_0439: Unknown result type (might be due to invalid IL or missing references)
		//IL_0443: Expected O, but got Unknown
		//IL_0446: Unknown result type (might be due to invalid IL or missing references)
		//IL_0450: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			menuAddServerViaClipboard = (MenuItem)target;
			break;
		case 2:
			menuAddServerViaScan = (MenuItem)target;
			break;
		case 3:
			menuAddServerViaImage = (MenuItem)target;
			break;
		case 4:
			menuAddCustomServer = (MenuItem)target;
			break;
		case 5:
			menuAddPolicyGroupServer = (MenuItem)target;
			break;
		case 6:
			menuAddProxyChainServer = (MenuItem)target;
			break;
		case 7:
			menuAddCustomOutboundServer = (MenuItem)target;
			break;
		case 8:
			menuAddVmessServer = (MenuItem)target;
			break;
		case 9:
			menuAddVlessServer = (MenuItem)target;
			break;
		case 10:
			menuAddShadowsocksServer = (MenuItem)target;
			break;
		case 11:
			menuAddTrojanServer = (MenuItem)target;
			break;
		case 12:
			menuAddHysteria2Server = (MenuItem)target;
			break;
		case 13:
			menuAddWireguardServer = (MenuItem)target;
			break;
		case 14:
			menuAddMasqueServer = (MenuItem)target;
			break;
		case 15:
			menuAddSlipNetServer = (MenuItem)target;
			break;
		case 16:
			menuAddSocksServer = (MenuItem)target;
			break;
		case 17:
			menuAddHttpServer = (MenuItem)target;
			break;
		case 18:
			menuAddTuicServer = (MenuItem)target;
			break;
		case 19:
			menuAddAnytlsServer = (MenuItem)target;
			break;
		case 20:
			menuAddNaiveServer = (MenuItem)target;
			break;
		case 21:
			menuSubSetting = (MenuItem)target;
			break;
		case 22:
			menuSubUpdate = (MenuItem)target;
			break;
		case 23:
			menuSubUpdateViaProxy = (MenuItem)target;
			break;
		case 24:
			menuSubGroupUpdate = (MenuItem)target;
			break;
		case 25:
			menuSubGroupUpdateViaProxy = (MenuItem)target;
			break;
		case 26:
			menuOptionSetting = (MenuItem)target;
			break;
		case 27:
			menuRoutingSetting = (MenuItem)target;
			break;
		case 28:
			menuDNSSetting = (MenuItem)target;
			break;
		case 29:
			menuFullConfigTemplate = (MenuItem)target;
			break;
		case 30:
			menuGlobalHotkeySetting = (MenuItem)target;
			break;
		case 31:
			menuRebootAsAdmin = (MenuItem)target;
			break;
		case 32:
			menuSettingsSetUWP = (MenuItem)target;
			break;
		case 33:
			menuClearServerStatistics = (MenuItem)target;
			break;
		case 34:
			menuRegionalPresetsDefault = (MenuItem)target;
			break;
		case 35:
			menuRegionalPresetsRussia = (MenuItem)target;
			break;
		case 36:
			menuRegionalPresetsIran = (MenuItem)target;
			break;
		case 37:
			menuBackupAndRestore = (MenuItem)target;
			break;
		case 38:
			menuOpenTheFileLocation = (MenuItem)target;
			break;
		case 39:
			menuHelp = (MenuItem)target;
			break;
		case 40:
			menuCheckUpdate = (MenuItem)target;
			break;
		case 41:
			menuReload = (MenuItem)target;
			break;
		case 42:
			menuPromotion = (MenuItem)target;
			break;
		case 43:
			menuClose = (MenuItem)target;
			break;
		case 44:
			pbTheme = (ContentControl)target;
			break;
		case 45:
			btnNewUpdate = (Button)target;
			break;
		case 46:
			contentStatusBarView = (ContentControl)target;
			break;
		case 47:
			gridMain = (Grid)target;
			break;
		case 48:
			tabProfiles = (ContentControl)target;
			break;
		case 49:
			tabMain = (TabControl)target;
			break;
		case 50:
			tabMsgView = (TabItem)target;
			break;
		case 51:
			tabClashProxies = (TabItem)target;
			break;
		case 52:
			tabClashConnections = (TabItem)target;
			break;
		case 53:
			gridMain1 = (Grid)target;
			break;
		case 54:
			tabProfiles1 = (ContentControl)target;
			break;
		case 55:
			tabMain1 = (TabControl)target;
			break;
		case 56:
			tabMsgView1 = (TabItem)target;
			break;
		case 57:
			tabClashProxies1 = (TabItem)target;
			break;
		case 58:
			tabClashConnections1 = (TabItem)target;
			break;
		case 59:
			gridMain2 = (Grid)target;
			break;
		case 60:
			tabMain2 = (TabControl)target;
			break;
		case 61:
			tabProfiles2 = (TabItem)target;
			break;
		case 62:
			tabMsgView2 = (TabItem)target;
			break;
		case 63:
			tabClashProxies2 = (TabItem)target;
			break;
		case 64:
			tabClashConnections2 = (TabItem)target;
			break;
		case 65:
			MainSnackbar = (Snackbar)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
