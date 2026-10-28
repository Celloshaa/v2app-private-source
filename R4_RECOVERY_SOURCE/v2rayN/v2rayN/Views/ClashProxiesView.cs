using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.ViewModels;

namespace v2rayN.Views;

public class ClashProxiesView : ReactiveUserControl<ClashProxiesViewModel>, IComponentConnector
{
	internal ComboBox cmbRulemode;

	internal ComboBox cmbSorting;

	internal Button menuProxiesReload;

	internal Button menuGroupProxiesDelaytest;

	internal ToggleButton togAutoRefresh;

	internal ListView lstProxyGroups;

	internal ListView lstProxyDetails;

	internal MenuItem menuProxyDelaytest;

	internal MenuItem menuProxiesSelectActivity;

	private bool _contentLoaded;

	public ClashProxiesView()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		InitializeComponent();
		((Control)lstProxyDetails).PreviewMouseDoubleClick += new MouseButtonEventHandler(lstProxyDetails_PreviewMouseDoubleClick);
		this.WhenActivated<ClashProxiesView>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (ClashProxiesViewModel vm) => vm.ProxyGroups, (ClashProxiesView v) => ((ItemsControl)v.lstProxyGroups).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ClashProxiesViewModel vm) => vm.SelectedGroup, (ClashProxiesView v) => ((Selector)v.lstProxyGroups).SelectedItem).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ClashProxiesViewModel vm) => vm.ProxyDetails, (ClashProxiesView v) => ((ItemsControl)v.lstProxyDetails).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ClashProxiesViewModel vm) => vm.SelectedDetail, (ClashProxiesView v) => ((Selector)v.lstProxyDetails).SelectedItem).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ClashProxiesViewModel vm) => vm.ProxiesReloadCmd, (ClashProxiesView v) => v.menuProxiesReload).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ClashProxiesViewModel vm) => vm.GroupProxiesDelayTestCmd, (ClashProxiesView v) => v.menuGroupProxiesDelaytest).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ClashProxiesViewModel vm) => vm.ProxyDelayTestCmd, (ClashProxiesView v) => v.menuProxyDelaytest).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ClashProxiesViewModel vm) => vm.ProxiesSelectActivityCmd, (ClashProxiesView v) => v.menuProxiesSelectActivity).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ClashProxiesViewModel vm) => vm.ClashModes, (ClashProxiesView v) => ((ItemsControl)v.cmbRulemode).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ClashProxiesViewModel vm) => vm.RuleModeSelected, (ClashProxiesView v) => ((Selector)v.cmbRulemode).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ClashProxiesViewModel vm) => vm.SortingSelected, (ClashProxiesView v) => ((Selector)v.cmbSorting).SelectedIndex).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ClashProxiesViewModel vm) => vm.AutoRefresh, (ClashProxiesView v) => v.togAutoRefresh.IsChecked).DisposeWith(disposables);
		});
	}

	private void ProxiesView_KeyDown(object sender, KeyEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Invalid comparison between Unknown and I4
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Invalid comparison between Unknown and I4
		Key key = e.Key;
		if ((int)key != 6)
		{
			if ((int)key == 94)
			{
				base.ViewModel?.ProxiesReload();
			}
		}
		else
		{
			base.ViewModel?.SetActiveProxy();
		}
	}

	private void lstProxyDetails_PreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		base.ViewModel?.SetActiveProxy();
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/clashproxiesview.xaml", UriKind.Relative);
			Application.LoadComponent((object)this, uri);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected O, but got Unknown
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Expected O, but got Unknown
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Expected O, but got Unknown
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Expected O, but got Unknown
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Expected O, but got Unknown
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Expected O, but got Unknown
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Expected O, but got Unknown
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected O, but got Unknown
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected O, but got Unknown
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			((UIElement)(ClashProxiesView)target).KeyDown += new KeyEventHandler(ProxiesView_KeyDown);
			break;
		case 2:
			cmbRulemode = (ComboBox)target;
			break;
		case 3:
			cmbSorting = (ComboBox)target;
			break;
		case 4:
			menuProxiesReload = (Button)target;
			break;
		case 5:
			menuGroupProxiesDelaytest = (Button)target;
			break;
		case 6:
			togAutoRefresh = (ToggleButton)target;
			break;
		case 7:
			lstProxyGroups = (ListView)target;
			break;
		case 8:
			lstProxyDetails = (ListView)target;
			break;
		case 9:
			menuProxyDelaytest = (MenuItem)target;
			break;
		case 10:
			menuProxiesSelectActivity = (MenuItem)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
