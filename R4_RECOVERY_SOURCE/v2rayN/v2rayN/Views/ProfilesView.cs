using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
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
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class ProfilesView : ReactiveUserControl<ProfilesViewModel>, IComponentConnector, IStyleConnector
{
	private static Config _config;

	private static readonly string _tag = "ProfilesView";

	private Point startPoint;

	private int startIndex = -1;

	private readonly string formatData = "ProfileItemModel";

	internal ListBox lstGroup;

	internal Button btnEditSub;

	internal Button btnAddSub;

	internal TextBox txtServerFilter;

	internal Button btnAutofitColumnWidth;

	internal Button btnFastRealPing;

	internal Button menuMixedTestServer;

	internal Button btnCancelSmartTest;

	internal TextBlock txtActiveRoute;

	internal TextBlock txtSmartTestStatus;

	internal DataGrid lstProfiles;

	internal ContextMenu profilesContextMenu;

	internal MenuItem menuSetDefaultServer;

	internal MenuItem menuEditServer;

	internal MenuItem menuFindWorkingDomain;

	internal MenuItem menuSlipNetTools;

	internal MenuItem menuAdvancedStrategies;

	internal MenuItem menuCopyServer;

	internal MenuItem menuRemoveServer;

	internal MenuItem menuRemoveDuplicateServer;

	internal MenuItem menuRemoveInvalidServerResult;

	internal MenuItem menuTcpingServer;

	internal MenuItem menuRealPingServer;

	internal MenuItem menuUdpTestServer;

	internal MenuItem menuSpeedServer;

	internal MenuItem menuSortServerResult;

	internal MenuItem menuMoveToGroup;

	internal ComboBox cmbMoveToGroup;

	internal MenuItem menuMoveTop;

	internal MenuItem menuMoveUp;

	internal MenuItem menuMoveDown;

	internal MenuItem menuMoveBottom;

	internal MenuItem menuSelectAll;

	internal MenuItem menuShareServer;

	internal MenuItem menuExport2ClientConfig;

	internal MenuItem menuExport2ClientConfigClipboard;

	internal MenuItem menuExport2ShareUrl;

	internal MenuItem menuExport2ShareUrlBase64;

	internal MenuItem menuExport2InnerUri;

	internal MenuItem menuGenGroupAllServer;

	internal MenuItem menuGenGroupRegionServer;

	internal MyDGTextColumn colTodayUp;

	internal MyDGTextColumn colIpInfo;

	internal MyDGTextColumn colTodayDown;

	internal MyDGTextColumn colTotalUp;

	internal MyDGTextColumn colTotalDown;

	private bool _contentLoaded;

	public ProfilesView()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected O, but got Unknown
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Expected O, but got Unknown
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Expected O, but got Unknown
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected O, but got Unknown
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Expected O, but got Unknown
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Expected O, but got Unknown
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Expected O, but got Unknown
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Expected O, but got Unknown
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Expected O, but got Unknown
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Expected O, but got Unknown
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Expected O, but got Unknown
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Expected O, but got Unknown
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Expected O, but got Unknown
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Expected O, but got Unknown
		InitializeComponent();
		ListBox obj = lstGroup;
		Rect workArea = SystemParameters.WorkArea;
		((FrameworkElement)obj).MaxHeight = Math.Floor(((Rect)(ref workArea)).Height * 0.2 / 40.0) * 40.0;
		_config = AppManager.Instance.Config;
		((ButtonBase)btnAutofitColumnWidth).Click += new RoutedEventHandler(BtnAutofitColumnWidth_Click);
		((UIElement)txtServerFilter).PreviewKeyDown += new KeyEventHandler(TxtServerFilter_PreviewKeyDown);
		((UIElement)lstProfiles).PreviewKeyDown += new KeyEventHandler(LstProfiles_PreviewKeyDown);
		((Selector)lstProfiles).SelectionChanged += new SelectionChangedEventHandler(LstProfiles_SelectionChanged);
		lstProfiles.LoadingRow += LstProfiles_LoadingRow;
		menuSelectAll.Click += new RoutedEventHandler(menuSelectAll_Click);
		((ButtonBase)btnCancelSmartTest).Click += (RoutedEventHandler)delegate
		{
			base.ViewModel?.CancelSmartTest();
		};
		profilesContextMenu.Opened += (RoutedEventHandler)async delegate
		{
			await UpdateContextToolsStateAsync();
		};
		menuFindWorkingDomain.Click += (RoutedEventHandler)async delegate
		{
			await OpenDomainToolsAsync();
		};
		menuSlipNetTools.Click += (RoutedEventHandler)async delegate
		{
			await OpenSlipNetToolsAsync();
		};
		menuAdvancedStrategies.Click += (RoutedEventHandler)async delegate
		{
			await OpenAdvancedStrategiesAsync();
		};
		if (_config.UiItem.EnableDragDropSort)
		{
			((UIElement)lstProfiles).AllowDrop = true;
			((UIElement)lstProfiles).PreviewMouseLeftButtonDown += new MouseButtonEventHandler(LstProfiles_PreviewMouseLeftButtonDown);
			((UIElement)lstProfiles).MouseMove += new MouseEventHandler(LstProfiles_MouseMove);
			((UIElement)lstProfiles).DragEnter += new DragEventHandler(LstProfiles_DragEnter);
			((UIElement)lstProfiles).Drop += new DragEventHandler(LstProfiles_Drop);
		}
		this.WhenActivated<ProfilesView>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (ProfilesViewModel vm) => vm.ProfileItems, (ProfilesView v) => ((ItemsControl)v.lstProfiles).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ProfilesViewModel vm) => vm.SelectedProfile, (ProfilesView v) => ((Selector)v.lstProfiles).SelectedItem).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ProfilesViewModel vm) => vm.SubItems, (ProfilesView v) => ((ItemsControl)v.lstGroup).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ProfilesViewModel vm) => vm.SelectedSub, (ProfilesView v) => ((Selector)v.lstGroup).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ProfilesViewModel vm) => vm.ServerFilter, (ProfilesView v) => v.txtServerFilter.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ProfilesViewModel vm) => vm.ActiveRouteLabel, (ProfilesView v) => v.txtActiveRoute.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ProfilesViewModel vm) => vm.SmartTestStatus, (ProfilesView v) => v.txtSmartTestStatus.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ProfilesViewModel vm) => vm.IsSmartTesting, (ProfilesView v) => ((UIElement)v.btnCancelSmartTest).Visibility, null, new BooleanToVisibilityTypeConverter()).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.AddSubCmd, (ProfilesView v) => v.btnAddSub).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.EditSubCmd, (ProfilesView v) => v.btnEditSub).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.EditServerCmd, (ProfilesView v) => v.menuEditServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.RemoveServerCmd, (ProfilesView v) => v.menuRemoveServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.RemoveDuplicateServerCmd, (ProfilesView v) => v.menuRemoveDuplicateServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.CopyServerCmd, (ProfilesView v) => v.menuCopyServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.SetDefaultServerCmd, (ProfilesView v) => v.menuSetDefaultServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.ShareServerCmd, (ProfilesView v) => v.menuShareServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.GenGroupAllServerCmd, (ProfilesView v) => v.menuGenGroupAllServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.GenGroupRegionServerCmd, (ProfilesView v) => v.menuGenGroupRegionServer).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ProfilesViewModel vm) => vm.SubItems, (ProfilesView v) => ((ItemsControl)v.cmbMoveToGroup).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ProfilesViewModel vm) => vm.SelectedMoveToGroup, (ProfilesView v) => ((Selector)v.cmbMoveToGroup).SelectedItem).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.MoveTopCmd, (ProfilesView v) => v.menuMoveTop).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.MoveUpCmd, (ProfilesView v) => v.menuMoveUp).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.MoveDownCmd, (ProfilesView v) => v.menuMoveDown).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.MoveBottomCmd, (ProfilesView v) => v.menuMoveBottom).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.MixedTestServerCmd, (ProfilesView v) => v.menuMixedTestServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.TcpingServerCmd, (ProfilesView v) => v.menuTcpingServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.RealPingServerCmd, (ProfilesView v) => v.menuRealPingServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.UdpTestServerCmd, (ProfilesView v) => v.menuUdpTestServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.SpeedServerCmd, (ProfilesView v) => v.menuSpeedServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.SortServerResultCmd, (ProfilesView v) => v.menuSortServerResult).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.RemoveInvalidServerResultCmd, (ProfilesView v) => v.menuRemoveInvalidServerResult).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.FastRealPingCmd, (ProfilesView v) => v.btnFastRealPing).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.Export2ClientConfigCmd, (ProfilesView v) => v.menuExport2ClientConfig).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.Export2ClientConfigClipboardCmd, (ProfilesView v) => v.menuExport2ClientConfigClipboard).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.Export2ShareUrlCmd, (ProfilesView v) => v.menuExport2ShareUrl).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.Export2ShareUrlBase64Cmd, (ProfilesView v) => v.menuExport2ShareUrlBase64).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesViewModel vm) => vm.Export2InnerUriCmd, (ProfilesView v) => v.menuExport2InnerUri).DisposeWith(disposables);
			base.ViewModel.ShowYesNoInteraction.RegisterHandler(delegate(IInteractionContext<string, bool> interaction)
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Invalid comparison between Unknown and I4
				bool output = (int)UI.ShowYesNo(interaction.Input) != 7;
				interaction.SetOutput(output);
			}).DisposeWith(disposables);
			base.ViewModel.SaveFileDialogInteraction.RegisterHandler(async delegate(IInteractionContext<ProfileItem, bool> interaction)
			{
				ProfilesViewModel viewModel = base.ViewModel;
				if (viewModel == null)
				{
					interaction.SetOutput(output: false);
				}
				else
				{
					ProfileItem input = interaction.Input;
					if (UI.SaveFileDialog(out string fileName, "Config|*.json") != true)
					{
						interaction.SetOutput(output: false);
					}
					else
					{
						await viewModel.Export2ClientConfigResult(fileName, input);
						interaction.SetOutput(output: true);
					}
				}
			}).DisposeWith(disposables);
			base.ViewModel.SetClipboardDataInteraction.RegisterHandler(delegate(IInteractionContext<string, RxVoid> interaction)
			{
				WindowsUtils.SetClipboardData(interaction.Input);
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
			base.ViewModel.ProfilesFocusInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, RxVoid> interaction)
			{
				((UIElement)lstProfiles).Focus();
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
			base.ViewModel.ShareServerInteraction.RegisterHandler(async delegate(IInteractionContext<string, RxVoid> interaction)
			{
				string input = interaction.Input;
				if (input.IsNullOrEmpty())
				{
					interaction.SetOutput(RxVoid.Default);
				}
				else
				{
					await ShareServer(input);
					interaction.SetOutput(RxVoid.Default);
				}
			}).DisposeWith(disposables);
			base.ViewModel.DispatcherRefreshServersBizInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, RxVoid> interaction)
			{
				Application current = Application.Current;
				if (current != null)
				{
					((DispatcherObject)current).Dispatcher.Invoke((Action)RefreshServersBiz, (DispatcherPriority)9);
				}
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
			base.ViewModel.AdjustMainLvColWidthInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, RxVoid> interaction)
			{
				AutofitColumnWidth();
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
			AppEvents.AppExitRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(delegate
			{
				StorageUI();
			})
				.DisposeWith(disposables);
		});
		RestoreUI();
	}

	public async Task ShareServer(string url)
	{
		ImageSource qRCode = QRCodeWindowsUtils.GetQRCode(url);
		QrcodeView qrcodeView = new QrcodeView();
		qrcodeView.imgQrcode.Source = qRCode;
		qrcodeView.txtContent.Text = url;
		await DialogHost.Show(qrcodeView, "RootDialog");
	}

	public void RefreshServersBiz()
	{
		if (((Selector)lstProfiles).SelectedIndex > 0)
		{
			lstProfiles.ScrollIntoView(((Selector)lstProfiles).SelectedItem, (DataGridColumn)null);
		}
	}

	private void LstProfiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.SelectedProfiles = ((MultiSelector)lstProfiles).SelectedItems.Cast<ProfileItemModel>().ToList();
		}
	}

	private async Task UpdateContextToolsStateAsync()
	{
		((UIElement)menuFindWorkingDomain).IsEnabled = false;
		((UIElement)menuSlipNetTools).IsEnabled = false;
		((UIElement)menuAdvancedStrategies).IsEnabled = true;
		ProfileItemModel obj = base.ViewModel?.SelectedProfile;
		string profileIndexId = ProfilesViewModel.GetProfileIndexId(obj);
		if (obj != null && !profileIndexId.IsNullOrEmpty())
		{
			ProfileItem profileItem = await AppManager.Instance.GetProfileItem(profileIndexId);
			if (profileItem != null)
			{
				ConnectionLabNodeItem connectionLabNodeItem = ConnectionLabManager.Instance.BuildMatrix(new global::_003C_003Ez__ReadOnlySingleElementList<ProfileItem>(profileItem)).Single();
				((UIElement)menuFindWorkingDomain).IsEnabled = connectionLabNodeItem.CanResolveDomains;
				((UIElement)menuSlipNetTools).IsEnabled = connectionLabNodeItem.CanScanSlipNet;
			}
		}
	}

	private async void FindDomainsColumn_Click(object sender, RoutedEventArgs e)
	{
		Button val = (Button)((sender is Button) ? sender : null);
		if (val != null && ((FrameworkElement)val).DataContext is ProfileItemModel profile)
		{
			await OpenDomainToolsAsync(ProfilesViewModel.GetProfileIndexId(profile));
		}
	}

	private async Task OpenDomainToolsAsync()
	{
		await OpenDomainToolsAsync(ProfilesViewModel.GetProfileIndexId(base.ViewModel?.SelectedProfile));
	}

	private async Task OpenDomainToolsAsync(string profileIndexId)
	{
		if (profileIndexId.IsNullOrEmpty())
		{
			return;
		}
		ProfileItem profileItem = await AppManager.Instance.GetProfileItem(profileIndexId);
		if (profileItem != null)
		{
			DomainResolverWindow domainResolverWindow = new DomainResolverWindow(profileItem);
			Application current = Application.Current;
			((Window)domainResolverWindow).Owner = ((current != null) ? current.MainWindow : null);
			((Window)domainResolverWindow).ShowDialog();
			if (base.ViewModel != null)
			{
				await base.ViewModel.RefreshServersBiz();
			}
		}
	}

	private async Task OpenSlipNetToolsAsync()
	{
		ProfilesViewModel? viewModel = base.ViewModel;
		if (viewModel != null && viewModel.SelectedProfile?.ConfigType == EConfigType.SlipNet)
		{
			await base.ViewModel.EditServerAsync();
		}
	}

	private async Task OpenAdvancedStrategiesAsync()
	{
		BypassLabWindow bypassLabWindow = new BypassLabWindow();
		Application current = Application.Current;
		((Window)bypassLabWindow).Owner = ((current != null) ? current.MainWindow : null);
		((Window)bypassLabWindow).ShowDialog();
		if (base.ViewModel != null)
		{
			await base.ViewModel.RefreshServersBiz();
		}
	}

	private void LstProfiles_LoadingRow(object? sender, DataGridRowEventArgs e)
	{
		e.Row.Header = $" {checked(e.Row.GetIndex() + 1)}";
	}

	private async void LstProfiles_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		ProfilesViewModel? viewModel = base.ViewModel;
		if ((viewModel != null && viewModel.SelectedProfile?.IsConnectionCondition == true) || _config.UiItem.DoubleClick2Activate)
		{
			if (base.ViewModel != null)
			{
				await base.ViewModel.ActivateSelectedAsync();
			}
		}
		else if (base.ViewModel != null)
		{
			await base.ViewModel.EditServerAsync();
		}
	}

	private void LstProfiles_ColumnHeader_Click(object sender, RoutedEventArgs e)
	{
		DataGridColumnHeader val = (DataGridColumnHeader)((sender is DataGridColumnHeader) ? sender : null);
		if (val != null && ((Control)val).TabIndex >= 0 && val.Column != null)
		{
			string exName = ((MyDGTextColumn)(object)val.Column).ExName;
			base.ViewModel?.SortServer(exName);
		}
	}

	private void menuSelectAll_Click(object sender, RoutedEventArgs e)
	{
		((MultiSelector)lstProfiles).SelectAll();
	}

	private void LstProfiles_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Invalid comparison between Unknown and I4
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Invalid comparison between Unknown and I4
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Expected I4, but got Unknown
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Invalid comparison between Unknown and I4
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Invalid comparison between Unknown and I4
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Invalid comparison between Unknown and I4
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Invalid comparison between Unknown and I4
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Invalid comparison between Unknown and I4
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Invalid comparison between Unknown and I4
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Invalid comparison between Unknown and I4
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Invalid comparison between Unknown and I4
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Invalid comparison between Unknown and I4
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Invalid comparison between Unknown and I4
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Invalid comparison between Unknown and I4
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Invalid comparison between Unknown and I4
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Invalid comparison between Unknown and I4
		Key key;
		if (Keyboard.IsKeyDown((Key)118) || Keyboard.IsKeyDown((Key)119))
		{
			key = e.Key;
			if ((int)key <= 58)
			{
				switch (key - 44)
				{
				case 0:
					menuSelectAll_Click(null, null);
					return;
				case 2:
					base.ViewModel?.Export2ShareUrlAsync(blEncode: false);
					return;
				case 3:
					base.ViewModel?.EditServerAsync();
					return;
				case 5:
					base.ViewModel?.ShareServerAsync();
					return;
				case 4:
					base.ViewModel?.ServerSpeedtest(ESpeedActionType.Mixedtest);
					return;
				case 1:
					return;
				}
				if ((int)key == 58)
				{
					base.ViewModel?.ServerSpeedtest(ESpeedActionType.Tcping);
				}
			}
			else if ((int)key != 61)
			{
				if ((int)key == 63)
				{
					base.ViewModel?.ServerSpeedtest(ESpeedActionType.Speedtest);
				}
			}
			else
			{
				base.ViewModel?.ServerSpeedtest(ESpeedActionType.Realping);
			}
			return;
		}
		key = e.Key;
		if ((int)key <= 32)
		{
			if ((int)key <= 6)
			{
				if ((int)key != 2)
				{
					if ((int)key == 6 && base.ViewModel != null)
					{
						base.ViewModel.ActivateSelectedAsync();
					}
					return;
				}
			}
			else
			{
				if ((int)key == 13)
				{
					base.ViewModel?.ServerSpeedtestStop();
					return;
				}
				if ((int)key != 32)
				{
					return;
				}
			}
			base.ViewModel?.RemoveServerAsync();
		}
		else if ((int)key <= 47)
		{
			if ((int)key != 45)
			{
				if ((int)key == 47)
				{
					base.ViewModel?.MoveServer(EMove.Down);
				}
			}
			else
			{
				base.ViewModel?.MoveServer(EMove.Bottom);
			}
		}
		else if ((int)key != 63)
		{
			if ((int)key == 64)
			{
				base.ViewModel?.MoveServer(EMove.Up);
			}
		}
		else
		{
			base.ViewModel?.MoveServer(EMove.Top);
		}
	}

	private void BtnAutofitColumnWidth_Click(object sender, RoutedEventArgs e)
	{
		AutofitColumnWidth();
	}

	private void AutofitColumnWidth()
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			foreach (DataGridColumn column in lstProfiles.Columns)
			{
				column.Width = new DataGridLength(1.0, (DataGridLengthUnitType)0);
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void TxtServerFilter_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Invalid comparison between Unknown and I4
		if ((int)e.Key == 6)
		{
			base.ViewModel?.RefreshServers();
		}
	}

	private void RestoreUI()
	{
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			List<ColumnItem> list = _config.UiItem.MainColumnItem.OrderBy((ColumnItem t) => t.Index).ToList();
			int num = 0;
			foreach (ColumnItem item in list)
			{
				foreach (MyDGTextColumn item2 in lstProfiles.Columns.Cast<MyDGTextColumn>())
				{
					if (item2.ExName == item.Name)
					{
						if (item.Width < 0)
						{
							((DataGridColumn)item2).Visibility = (Visibility)1;
						}
						else
						{
							((DataGridColumn)item2).Width = DataGridLength.op_Implicit((double)item.Width);
							((DataGridColumn)item2).DisplayIndex = checked(num++);
						}
						if (item.Name.StartsWith("to", StringComparison.CurrentCultureIgnoreCase))
						{
							((DataGridColumn)item2).Visibility = (Visibility)(!_config.GuiItem.EnableStatistics);
						}
						if (item.Name.Equals("IpInfo", StringComparison.CurrentCultureIgnoreCase))
						{
							((DataGridColumn)item2).Visibility = (Visibility)((!_config.SpeedTestItem.IPAPIUrl.IsNotEmpty() || _config.UiItem.HideColumnIpInfo) ? 1 : 0);
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void StorageUI()
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		checked
		{
			try
			{
				List<ColumnItem> list = new List<ColumnItem>();
				foreach (MyDGTextColumn item in lstProfiles.Columns.Cast<MyDGTextColumn>())
				{
					list.Add(new ColumnItem
					{
						Name = item.ExName,
						Width = (int)((unchecked((int)((DataGridColumn)item).Visibility) == 0) ? ((DataGridColumn)item).ActualWidth : (-1.0)),
						Index = ((DataGridColumn)item).DisplayIndex
					});
				}
				_config.UiItem.MainColumnItem = list;
			}
			catch (Exception ex)
			{
				Logging.SaveLog(_tag, ex);
			}
		}
	}

	private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
	{
		do
		{
			if (current is T)
			{
				return (T)(object)current;
			}
			current = VisualTreeHelper.GetParent(current);
		}
		while (current != null);
		return default(T);
	}

	private void LstProfiles_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		startPoint = ((MouseEventArgs)e).GetPosition((IInputElement)null);
	}

	private void LstProfiles_MouseMove(object sender, MouseEventArgs e)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Invalid comparison between Unknown and I4
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Expected O, but got Unknown
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Expected O, but got Unknown
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		Point position = e.GetPosition((IInputElement)null);
		Vector val = startPoint - position;
		if ((int)e.LeftButton != 1 || (!(Math.Abs(((Vector)(ref val)).X) > SystemParameters.MinimumHorizontalDragDistance) && !(Math.Abs(((Vector)(ref val)).Y) > SystemParameters.MinimumVerticalDragDistance)))
		{
			return;
		}
		DataGrid val2 = (DataGrid)((sender is DataGrid) ? sender : null);
		if (val2 == null)
		{
			return;
		}
		DataGridRow val3 = FindAncestor<DataGridRow>((DependencyObject)((RoutedEventArgs)e).OriginalSource);
		if (val3 == null)
		{
			return;
		}
		ProfileItemModel profileItemModel = (ProfileItemModel)((ItemsControl)val2).ItemContainerGenerator.ItemFromContainer((DependencyObject)(object)val3);
		if (profileItemModel != null)
		{
			string effectiveId = ProfilesViewModel.GetProfileIndexId(profileItemModel);
			List<ProfileItemModel> list = base.ViewModel?.ProfileItems.Where((ProfileItemModel x) => !x.IsConnectionCondition).ToList() ?? new List<ProfileItemModel>();
			ProfileItemModel profileItemModel2 = list.FirstOrDefault((ProfileItemModel x) => x.IndexId == effectiveId);
			startIndex = ((profileItemModel2 == null) ? (-1) : list.IndexOf(profileItemModel2));
			if (startIndex >= 0)
			{
				DataObject val4 = new DataObject(formatData, (object)profileItemModel);
				DragDrop.DoDragDrop((DependencyObject)(object)val3, (object)val4, (DragDropEffects)3);
			}
		}
	}

	private void LstProfiles_DragEnter(object sender, DragEventArgs e)
	{
		if (!e.Data.GetDataPresent(formatData) || sender != ((RoutedEventArgs)e).Source)
		{
			e.Effects = (DragDropEffects)0;
		}
	}

	private void LstProfiles_Drop(object sender, DragEventArgs e)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Expected O, but got Unknown
		if (!e.Data.GetDataPresent(formatData) || sender != ((RoutedEventArgs)e).Source)
		{
			return;
		}
		DataGrid val = (DataGrid)((sender is DataGrid) ? sender : null);
		if (val == null)
		{
			return;
		}
		DataGridRow val2 = FindAncestor<DataGridRow>((DependencyObject)((RoutedEventArgs)e).OriginalSource);
		if (val2 == null)
		{
			e.Effects = (DragDropEffects)0;
			return;
		}
		ProfileItemModel profileItemModel = (ProfileItemModel)((ItemsControl)val).ItemContainerGenerator.ItemFromContainer((DependencyObject)(object)val2);
		if (profileItemModel == null)
		{
			e.Effects = (DragDropEffects)0;
			return;
		}
		string effectiveId = ProfilesViewModel.GetProfileIndexId(profileItemModel);
		profileItemModel = base.ViewModel?.ProfileItems.FirstOrDefault((ProfileItemModel x) => !x.IsConnectionCondition && x.IndexId == effectiveId);
		if (profileItemModel == null)
		{
			e.Effects = (DragDropEffects)0;
			return;
		}
		e.Effects = (DragDropEffects)2;
		base.ViewModel?.MoveServerTo(startIndex, profileItemModel);
		startIndex = -1;
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/profilesview.xaml", UriKind.Relative);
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
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Expected O, but got Unknown
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Expected O, but got Unknown
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Expected O, but got Unknown
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Expected O, but got Unknown
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Expected O, but got Unknown
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Expected O, but got Unknown
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Expected O, but got Unknown
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Expected O, but got Unknown
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Expected O, but got Unknown
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Expected O, but got Unknown
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Expected O, but got Unknown
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Expected O, but got Unknown
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Expected O, but got Unknown
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Expected O, but got Unknown
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Expected O, but got Unknown
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Expected O, but got Unknown
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Expected O, but got Unknown
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Expected O, but got Unknown
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Expected O, but got Unknown
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Expected O, but got Unknown
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Expected O, but got Unknown
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Expected O, but got Unknown
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Expected O, but got Unknown
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Expected O, but got Unknown
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Expected O, but got Unknown
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Expected O, but got Unknown
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Expected O, but got Unknown
		//IL_0232: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Expected O, but got Unknown
		//IL_023f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Expected O, but got Unknown
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Expected O, but got Unknown
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Expected O, but got Unknown
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Expected O, but got Unknown
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Expected O, but got Unknown
		//IL_0280: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Expected O, but got Unknown
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0297: Expected O, but got Unknown
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Expected O, but got Unknown
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b1: Expected O, but got Unknown
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Expected O, but got Unknown
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cb: Expected O, but got Unknown
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d8: Expected O, but got Unknown
		//IL_02db: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e5: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			lstGroup = (ListBox)target;
			break;
		case 2:
			btnEditSub = (Button)target;
			break;
		case 3:
			btnAddSub = (Button)target;
			break;
		case 4:
			txtServerFilter = (TextBox)target;
			break;
		case 5:
			btnAutofitColumnWidth = (Button)target;
			break;
		case 6:
			btnFastRealPing = (Button)target;
			break;
		case 7:
			menuMixedTestServer = (Button)target;
			break;
		case 8:
			btnCancelSmartTest = (Button)target;
			break;
		case 9:
			txtActiveRoute = (TextBlock)target;
			break;
		case 10:
			txtSmartTestStatus = (TextBlock)target;
			break;
		case 11:
			lstProfiles = (DataGrid)target;
			break;
		case 12:
			profilesContextMenu = (ContextMenu)target;
			break;
		case 13:
			menuSetDefaultServer = (MenuItem)target;
			break;
		case 14:
			menuEditServer = (MenuItem)target;
			break;
		case 15:
			menuFindWorkingDomain = (MenuItem)target;
			break;
		case 16:
			menuSlipNetTools = (MenuItem)target;
			break;
		case 17:
			menuAdvancedStrategies = (MenuItem)target;
			break;
		case 18:
			menuCopyServer = (MenuItem)target;
			break;
		case 19:
			menuRemoveServer = (MenuItem)target;
			break;
		case 20:
			menuRemoveDuplicateServer = (MenuItem)target;
			break;
		case 21:
			menuRemoveInvalidServerResult = (MenuItem)target;
			break;
		case 22:
			menuTcpingServer = (MenuItem)target;
			break;
		case 23:
			menuRealPingServer = (MenuItem)target;
			break;
		case 24:
			menuUdpTestServer = (MenuItem)target;
			break;
		case 25:
			menuSpeedServer = (MenuItem)target;
			break;
		case 26:
			menuSortServerResult = (MenuItem)target;
			break;
		case 27:
			menuMoveToGroup = (MenuItem)target;
			break;
		case 28:
			cmbMoveToGroup = (ComboBox)target;
			break;
		case 29:
			menuMoveTop = (MenuItem)target;
			break;
		case 30:
			menuMoveUp = (MenuItem)target;
			break;
		case 31:
			menuMoveDown = (MenuItem)target;
			break;
		case 32:
			menuMoveBottom = (MenuItem)target;
			break;
		case 33:
			menuSelectAll = (MenuItem)target;
			break;
		case 34:
			menuShareServer = (MenuItem)target;
			break;
		case 35:
			menuExport2ClientConfig = (MenuItem)target;
			break;
		case 36:
			menuExport2ClientConfigClipboard = (MenuItem)target;
			break;
		case 37:
			menuExport2ShareUrl = (MenuItem)target;
			break;
		case 38:
			menuExport2ShareUrlBase64 = (MenuItem)target;
			break;
		case 39:
			menuExport2InnerUri = (MenuItem)target;
			break;
		case 40:
			menuGenGroupAllServer = (MenuItem)target;
			break;
		case 41:
			menuGenGroupRegionServer = (MenuItem)target;
			break;
		case 45:
			colTodayUp = (MyDGTextColumn)target;
			break;
		case 46:
			colIpInfo = (MyDGTextColumn)target;
			break;
		case 47:
			colTodayDown = (MyDGTextColumn)target;
			break;
		case 48:
			colTotalUp = (MyDGTextColumn)target;
			break;
		case 49:
			colTotalDown = (MyDGTextColumn)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IStyleConnector.Connect(int connectionId, object target)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Expected O, but got Unknown
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Expected O, but got Unknown
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Expected O, but got Unknown
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Expected O, but got Unknown
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Expected O, but got Unknown
		switch (connectionId)
		{
		case 42:
		{
			EventSetter val = new EventSetter();
			val.Event = Control.MouseDoubleClickEvent;
			val.Handler = (Delegate)new MouseButtonEventHandler(LstProfiles_MouseDoubleClick);
			((Collection<SetterBase>)(object)((Style)target).Setters).Add((SetterBase)(object)val);
			break;
		}
		case 43:
		{
			EventSetter val = new EventSetter();
			val.Event = ButtonBase.ClickEvent;
			val.Handler = (Delegate)new RoutedEventHandler(LstProfiles_ColumnHeader_Click);
			((Collection<SetterBase>)(object)((Style)target).Setters).Add((SetterBase)(object)val);
			break;
		}
		case 44:
			((ButtonBase)(Button)target).Click += new RoutedEventHandler(FindDomainsColumn_Click);
			break;
		}
	}
}
