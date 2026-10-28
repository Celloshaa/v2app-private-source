using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using H.NotifyIcon;
using MaterialDesignThemes.Wpf;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.ViewModels;
using v2rayN.Common;
using v2rayN.Manager;

namespace v2rayN.Views;

public class StatusBarView : ReactiveUserControl<StatusBarViewModel>, IComponentConnector
{
	private static Config _config;

	internal TextBlock txtSpeedProxyDisplay;

	internal TextBlock txtSpeedDirectDisplay;

	internal TextBlock txtInboundDisplay;

	internal TextBlock txtInboundLanDisplay;

	internal StackPanel spEnableTun;

	internal ToggleButton togEnableTun;

	internal ComboBox cmbSystemProxy;

	internal ComboBox cmbRoutings2;

	internal ComboBox cmbBypassProfiles;

	internal Button btnBypassTest;

	internal Button btnBypassManage;

	internal Button btnDomainResolver;

	internal TextBlock txtRunningServerDisplay;

	internal TextBlock txtRunningInfoDisplay;

	internal TaskbarIcon tbNotify;

	internal MenuItem menuSystemProxyClear;

	internal PackIcon menuSystemProxyClear2;

	internal MenuItem menuSystemProxySet;

	internal PackIcon menuSystemProxySet2;

	internal MenuItem menuSystemProxyNothing;

	internal PackIcon menuSystemProxyNothing2;

	internal MenuItem menuSystemProxyPac;

	internal PackIcon menuSystemProxyPac2;

	internal Separator sepRoutings;

	internal MenuItem menuRoutings;

	internal ComboBox cmbRoutings;

	internal ComboBox cmbServers;

	internal MenuItem menuAddServerViaClipboard2;

	internal MenuItem menuAddServerViaScan2;

	internal MenuItem menuSubUpdate2;

	internal MenuItem menuSubUpdateViaProxy2;

	internal MenuItem menuCopyProxyCmdToClipboard;

	internal MenuItem menuExit;

	private bool _contentLoaded;

	public StatusBarView()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected O, but got Unknown
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Expected O, but got Unknown
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected O, but got Unknown
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Expected O, but got Unknown
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Expected O, but got Unknown
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Expected O, but got Unknown
		InitializeComponent();
		_config = AppManager.Instance.Config;
		menuExit.Click += new RoutedEventHandler(menuExit_Click);
		((UIElement)txtRunningServerDisplay).PreviewMouseDown += new MouseButtonEventHandler(txtRunningInfoDisplay_MouseDoubleClick);
		((UIElement)txtRunningInfoDisplay).PreviewMouseDown += new MouseButtonEventHandler(txtRunningInfoDisplay_MouseDoubleClick);
		((ButtonBase)btnBypassTest).Click += (RoutedEventHandler)async delegate
		{
			await OpenBypassLab(openTestTab: true);
		};
		((ButtonBase)btnBypassManage).Click += (RoutedEventHandler)async delegate
		{
			await OpenBypassLab(openTestTab: false);
		};
		((ButtonBase)btnDomainResolver).Click += (RoutedEventHandler)async delegate
		{
			await OpenDomainResolver();
		};
		this.WhenActivated<StatusBarView>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BlSystemProxyClear, (StatusBarView v) => ((UIElement)v.menuSystemProxyClear2).Visibility, BooleanToVisibilityHint.UseHidden, new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BlSystemProxySet, (StatusBarView v) => ((UIElement)v.menuSystemProxySet2).Visibility, BooleanToVisibilityHint.UseHidden, new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BlSystemProxyNothing, (StatusBarView v) => ((UIElement)v.menuSystemProxyNothing2).Visibility, BooleanToVisibilityHint.UseHidden, new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BlSystemProxyPac, (StatusBarView v) => ((UIElement)v.menuSystemProxyPac2).Visibility, BooleanToVisibilityHint.UseHidden, new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.SystemProxyClearCmd, (StatusBarView v) => v.menuSystemProxyClear).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.SystemProxySetCmd, (StatusBarView v) => v.menuSystemProxySet).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.SystemProxyNothingCmd, (StatusBarView v) => v.menuSystemProxyNothing).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.SystemProxyPacCmd, (StatusBarView v) => v.menuSystemProxyPac).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.RoutingItems, (StatusBarView v) => ((ItemsControl)v.cmbRoutings).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (StatusBarViewModel vm) => vm.SelectedRouting, (StatusBarView v) => ((Selector)v.cmbRoutings).SelectedItem).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BlRouting, (StatusBarView v) => ((UIElement)v.menuRoutings).Visibility).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BlRouting, (StatusBarView v) => ((UIElement)v.sepRoutings).Visibility).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.Servers, (StatusBarView v) => ((ItemsControl)v.cmbServers).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (StatusBarViewModel vm) => vm.SelectedServer, (StatusBarView v) => ((Selector)v.cmbServers).SelectedItem).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BlServers, (StatusBarView v) => ((UIElement)v.cmbServers).Visibility).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.AddServerViaClipboardCmd, (StatusBarView v) => v.menuAddServerViaClipboard2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.AddServerViaScanCmd, (StatusBarView v) => v.menuAddServerViaScan2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.SubUpdateCmd, (StatusBarView v) => v.menuSubUpdate2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.SubUpdateViaProxyCmd, (StatusBarView v) => v.menuSubUpdateViaProxy2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (StatusBarViewModel vm) => vm.CopyProxyCmdToClipboardCmd, (StatusBarView v) => v.menuCopyProxyCmdToClipboard).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.RunningServerToolTipText, (StatusBarView v) => v.tbNotify.ToolTipText).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.NotifyLeftClickCmd, (StatusBarView v) => v.tbNotify.LeftClickCommand).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.InboundDisplay, (StatusBarView v) => v.txtInboundDisplay.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.InboundLanDisplay, (StatusBarView v) => v.txtInboundLanDisplay.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.RunningServerDisplay, (StatusBarView v) => v.txtRunningServerDisplay.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.RunningInfoDisplay, (StatusBarView v) => v.txtRunningInfoDisplay.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.SpeedProxyDisplay, (StatusBarView v) => v.txtSpeedProxyDisplay.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.SpeedDirectDisplay, (StatusBarView v) => v.txtSpeedDirectDisplay.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (StatusBarViewModel vm) => vm.EnableTun, (StatusBarView v) => v.togEnableTun.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (StatusBarViewModel vm) => vm.SystemProxySelected, (StatusBarView v) => ((Selector)v.cmbSystemProxy).SelectedIndex).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.RoutingItems, (StatusBarView v) => ((ItemsControl)v.cmbRoutings2).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (StatusBarViewModel vm) => vm.SelectedRouting, (StatusBarView v) => ((Selector)v.cmbRoutings2).SelectedItem).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BlRouting, (StatusBarView v) => ((UIElement)v.cmbRoutings2).Visibility).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (StatusBarViewModel vm) => vm.BypassProfiles, (StatusBarView v) => ((ItemsControl)v.cmbBypassProfiles).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (StatusBarViewModel vm) => vm.SelectedBypassProfile, (StatusBarView v) => ((Selector)v.cmbBypassProfiles).SelectedItem).DisposeWith(disposables);
			base.ViewModel.SetClipboardDataInteraction.RegisterHandler(delegate(IInteractionContext<string, RxVoid> interaction)
			{
				WindowsUtils.SetClipboardData(interaction.Input);
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
			base.ViewModel.DispatcherRefreshIconInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, RxVoid> interaction)
			{
				Application current = Application.Current;
				if (current != null)
				{
					((DispatcherObject)current).Dispatcher.Invoke<Task>((Func<Task>)async delegate
					{
						await RefreshIcon();
					}, (DispatcherPriority)9);
				}
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
		});
		RefreshIcon();
	}

	private async Task RefreshIcon()
	{
		TaskbarIcon taskbarIcon = tbNotify;
		taskbarIcon.Icon = await WindowsManager.Instance.GetNotifyIcon(_config);
		Window mainWindow = Application.Current.MainWindow;
		if (mainWindow != null)
		{
			mainWindow.Icon = WindowsManager.Instance.GetAppIcon(_config);
		}
	}

	private async void menuExit_Click(object sender, RoutedEventArgs e)
	{
		tbNotify.Dispose();
		await AppManager.Instance.AppExitAsync(needShutdown: true);
	}

	private void txtRunningInfoDisplay_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		base.ViewModel?.TestServerAvailability();
	}

	private async Task OpenBypassLab(bool openTestTab)
	{
		BypassLabWindow bypassLabWindow = new BypassLabWindow(openTestTab);
		Application current = Application.Current;
		((Window)bypassLabWindow).Owner = ((current != null) ? current.MainWindow : null);
		((Window)bypassLabWindow).ShowDialog();
		if (base.ViewModel != null)
		{
			await base.ViewModel.RefreshServersBiz();
		}
	}

	private async Task OpenDomainResolver()
	{
		DomainResolverWindow domainResolverWindow = new DomainResolverWindow();
		Application current = Application.Current;
		((Window)domainResolverWindow).Owner = ((current != null) ? current.MainWindow : null);
		((Window)domainResolverWindow).ShowDialog();
		if (base.ViewModel != null)
		{
			await base.ViewModel.RefreshServersBiz();
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/statusbarview.xaml", UriKind.Relative);
			Application.LoadComponent((object)this, uri);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Expected O, but got Unknown
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Expected O, but got Unknown
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Expected O, but got Unknown
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected O, but got Unknown
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Expected O, but got Unknown
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Expected O, but got Unknown
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Expected O, but got Unknown
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Expected O, but got Unknown
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Expected O, but got Unknown
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Expected O, but got Unknown
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Expected O, but got Unknown
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Expected O, but got Unknown
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Expected O, but got Unknown
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Expected O, but got Unknown
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Expected O, but got Unknown
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Expected O, but got Unknown
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Expected O, but got Unknown
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Expected O, but got Unknown
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Expected O, but got Unknown
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Expected O, but got Unknown
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Expected O, but got Unknown
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Expected O, but got Unknown
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Expected O, but got Unknown
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0209: Expected O, but got Unknown
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Expected O, but got Unknown
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Expected O, but got Unknown
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Expected O, but got Unknown
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_023d: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			txtSpeedProxyDisplay = (TextBlock)target;
			break;
		case 2:
			txtSpeedDirectDisplay = (TextBlock)target;
			break;
		case 3:
			txtInboundDisplay = (TextBlock)target;
			break;
		case 4:
			txtInboundLanDisplay = (TextBlock)target;
			break;
		case 5:
			spEnableTun = (StackPanel)target;
			break;
		case 6:
			togEnableTun = (ToggleButton)target;
			break;
		case 7:
			cmbSystemProxy = (ComboBox)target;
			break;
		case 8:
			cmbRoutings2 = (ComboBox)target;
			break;
		case 9:
			cmbBypassProfiles = (ComboBox)target;
			break;
		case 10:
			btnBypassTest = (Button)target;
			break;
		case 11:
			btnBypassManage = (Button)target;
			break;
		case 12:
			btnDomainResolver = (Button)target;
			break;
		case 13:
			txtRunningServerDisplay = (TextBlock)target;
			break;
		case 14:
			txtRunningInfoDisplay = (TextBlock)target;
			break;
		case 15:
			tbNotify = (TaskbarIcon)target;
			break;
		case 16:
			menuSystemProxyClear = (MenuItem)target;
			break;
		case 17:
			menuSystemProxyClear2 = (PackIcon)target;
			break;
		case 18:
			menuSystemProxySet = (MenuItem)target;
			break;
		case 19:
			menuSystemProxySet2 = (PackIcon)target;
			break;
		case 20:
			menuSystemProxyNothing = (MenuItem)target;
			break;
		case 21:
			menuSystemProxyNothing2 = (PackIcon)target;
			break;
		case 22:
			menuSystemProxyPac = (MenuItem)target;
			break;
		case 23:
			menuSystemProxyPac2 = (PackIcon)target;
			break;
		case 24:
			sepRoutings = (Separator)target;
			break;
		case 25:
			menuRoutings = (MenuItem)target;
			break;
		case 26:
			cmbRoutings = (ComboBox)target;
			break;
		case 27:
			cmbServers = (ComboBox)target;
			break;
		case 28:
			menuAddServerViaClipboard2 = (MenuItem)target;
			break;
		case 29:
			menuAddServerViaScan2 = (MenuItem)target;
			break;
		case 30:
			menuSubUpdate2 = (MenuItem)target;
			break;
		case 31:
			menuSubUpdateViaProxy2 = (MenuItem)target;
			break;
		case 32:
			menuCopyProxyCmdToClipboard = (MenuItem)target;
			break;
		case 33:
			menuExit = (MenuItem)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
