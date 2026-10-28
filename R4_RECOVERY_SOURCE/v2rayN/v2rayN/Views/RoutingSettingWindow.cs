using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib;
using ServiceLib.Common;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class RoutingSettingWindow : WindowBase<RoutingSettingViewModel>, IComponentConnector
{
	internal Button menuRoutingAdvancedAdd2;

	internal Button menuRoutingAdvancedImportRules2;

	internal ComboBox cmbdomainStrategy;

	internal ComboBox cmbdomainStrategy4Singbox;

	internal TabControl tabAdvanced;

	internal DataGrid lstRoutings;

	internal MenuItem menuRoutingAdvancedAdd;

	internal MenuItem menuRoutingAdvancedRemove;

	internal MenuItem menuRoutingAdvancedSelectAll;

	internal MenuItem menuRoutingAdvancedSetDefault;

	internal MenuItem menuRoutingAdvancedImportRules;

	private bool _contentLoaded;

	public RoutingSettingWindow()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected O, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Expected O, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected O, but got Unknown
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		InitializeComponent();
		((Window)this).Closing += RoutingSettingWindow_Closing;
		((UIElement)this).PreviewKeyDown += new KeyEventHandler(RoutingSettingWindow_PreviewKeyDown);
		((Selector)lstRoutings).SelectionChanged += new SelectionChangedEventHandler(lstRoutings_SelectionChanged);
		((Control)lstRoutings).MouseDoubleClick += new MouseButtonEventHandler(LstRoutings_MouseDoubleClick);
		menuRoutingAdvancedSelectAll.Click += new RoutedEventHandler(menuRoutingAdvancedSelectAll_Click);
		((ItemsControl)cmbdomainStrategy).ItemsSource = Global.DomainStrategies;
		((ItemsControl)cmbdomainStrategy4Singbox).ItemsSource = Global.DomainStrategies4Sbox;
		this.WhenActivated<RoutingSettingWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (RoutingSettingViewModel vm) => vm.RoutingItems, (RoutingSettingWindow v) => ((ItemsControl)v.lstRoutings).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingSettingViewModel vm) => vm.SelectedSource, (RoutingSettingWindow v) => ((Selector)v.lstRoutings).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingSettingViewModel vm) => vm.DomainStrategy, (RoutingSettingWindow v) => v.cmbdomainStrategy.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingSettingViewModel vm) => vm.DomainStrategy4Singbox, (RoutingSettingWindow v) => v.cmbdomainStrategy4Singbox.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingSettingViewModel vm) => vm.RoutingAdvancedAddCmd, (RoutingSettingWindow v) => v.menuRoutingAdvancedAdd).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingSettingViewModel vm) => vm.RoutingAdvancedAddCmd, (RoutingSettingWindow v) => v.menuRoutingAdvancedAdd2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingSettingViewModel vm) => vm.RoutingAdvancedRemoveCmd, (RoutingSettingWindow v) => v.menuRoutingAdvancedRemove).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingSettingViewModel vm) => vm.RoutingAdvancedSetDefaultCmd, (RoutingSettingWindow v) => v.menuRoutingAdvancedSetDefault).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingSettingViewModel vm) => vm.RoutingAdvancedImportRulesCmd, (RoutingSettingWindow v) => v.menuRoutingAdvancedImportRules).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingSettingViewModel vm) => vm.RoutingAdvancedImportRulesCmd, (RoutingSettingWindow v) => v.menuRoutingAdvancedImportRules2).DisposeWith(disposables);
			base.ViewModel.ShowYesNoInteraction.RegisterHandler(delegate(IInteractionContext<string, bool> interaction)
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Invalid comparison between Unknown and I4
				bool output = (int)UI.ShowYesNo(interaction.Input) != 7;
				interaction.SetOutput(output);
			}).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private void RoutingSettingWindow_Closing(object? sender, CancelEventArgs e)
	{
		RoutingSettingViewModel? viewModel = base.ViewModel;
		if (viewModel != null && viewModel.IsModified)
		{
			((Window)this).DialogResult = true;
		}
	}

	private void RoutingSettingWindow_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Invalid comparison between Unknown and I4
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Invalid comparison between Unknown and I4
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Invalid comparison between Unknown and I4
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Invalid comparison between Unknown and I4
		if (Keyboard.IsKeyDown((Key)118) || Keyboard.IsKeyDown((Key)119))
		{
			if ((int)e.Key == 44)
			{
				((MultiSelector)lstRoutings).SelectAll();
			}
			return;
		}
		Key key = e.Key;
		if ((int)key != 2)
		{
			if ((int)key == 6)
			{
				base.ViewModel?.RoutingAdvancedSetDefault();
				return;
			}
			if ((int)key != 32)
			{
				return;
			}
		}
		base.ViewModel?.RoutingAdvancedRemoveAsync();
	}

	private void menuRoutingAdvancedSelectAll_Click(object sender, RoutedEventArgs e)
	{
		((MultiSelector)lstRoutings).SelectAll();
	}

	private void lstRoutings_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.SelectedSources = ((MultiSelector)lstRoutings).SelectedItems.Cast<RoutingItemModel>().ToList();
		}
	}

	private void LstRoutings_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		base.ViewModel?.RoutingAdvancedEditAsync(blNew: false);
	}

	private void linkdomainStrategy_Click(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart("https://xtls.github.io/config/routing.html");
	}

	private void linkdomainStrategy4Singbox_Click(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart("https://sing-box.sagernet.org/zh/configuration/route/rule_action/#strategy");
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/routingsettingwindow.xaml", UriKind.Relative);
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
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Expected O, but got Unknown
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Expected O, but got Unknown
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Expected O, but got Unknown
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected O, but got Unknown
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Expected O, but got Unknown
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Expected O, but got Unknown
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Expected O, but got Unknown
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected O, but got Unknown
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Expected O, but got Unknown
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Expected O, but got Unknown
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Expected O, but got Unknown
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Expected O, but got Unknown
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			menuRoutingAdvancedAdd2 = (Button)target;
			break;
		case 2:
			menuRoutingAdvancedImportRules2 = (Button)target;
			break;
		case 3:
			((Hyperlink)target).Click += new RoutedEventHandler(linkdomainStrategy_Click);
			break;
		case 4:
			cmbdomainStrategy = (ComboBox)target;
			break;
		case 5:
			((Hyperlink)target).Click += new RoutedEventHandler(linkdomainStrategy4Singbox_Click);
			break;
		case 6:
			cmbdomainStrategy4Singbox = (ComboBox)target;
			break;
		case 7:
			tabAdvanced = (TabControl)target;
			break;
		case 8:
			lstRoutings = (DataGrid)target;
			break;
		case 9:
			menuRoutingAdvancedAdd = (MenuItem)target;
			break;
		case 10:
			menuRoutingAdvancedRemove = (MenuItem)target;
			break;
		case 11:
			menuRoutingAdvancedSelectAll = (MenuItem)target;
			break;
		case 12:
			menuRoutingAdvancedSetDefault = (MenuItem)target;
			break;
		case 13:
			menuRoutingAdvancedImportRules = (MenuItem)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
