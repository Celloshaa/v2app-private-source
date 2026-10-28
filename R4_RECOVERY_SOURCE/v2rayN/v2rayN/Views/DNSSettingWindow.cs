using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib;
using ServiceLib.Common;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class DNSSettingWindow : WindowBase<DNSSettingViewModel>, IComponentConnector
{
	private static Config _config;

	internal Button btnSave;

	internal Button btnCancel;

	internal Grid gridBasicDNSSettings;

	internal TextBlock txtBasicDNSSettingsInvalid;

	internal ComboBox cmbDirectDNS;

	internal ComboBox cmbRemoteDNS;

	internal ComboBox cmbBootstrapDNS;

	internal ComboBox cmbDirectDNSStrategy;

	internal ComboBox cmbRemoteDNSStrategy;

	internal ComboBox cmbProxyDialDNSStrategy;

	internal ToggleButton togParallelQuery;

	internal ToggleButton togServeStale;

	internal ToggleButton togEnableHappyEyeballs;

	internal Grid gridAdvancedDNSSettings;

	internal TextBlock txtAdvancedDNSSettingsInvalid;

	internal ToggleButton togUseSystemHosts;

	internal ToggleButton togAddCommonHosts;

	internal ToggleButton togFakeIP;

	internal ComboBox cmbFakeIPRange;

	internal ToggleButton togBlockBindingQuery;

	internal ToggleButton togBlockAAAAQuery;

	internal ComboBox cmbDirectExpectedIPs;

	internal TextBox txtHosts;

	internal ToggleButton togRayCustomDNSEnableCompatible;

	internal Button btnImportDefConfig4V2rayCompatible;

	internal ToggleButton togUseSystemHostsCompatible;

	internal ComboBox cmbdomainStrategy4FreedomCompatible;

	internal ComboBox cmbdomainDNSAddressCompatible;

	internal TextBox txtnormalDNSCompatible;

	internal TextBox txttunDNSCompatible;

	internal ToggleButton togSBCustomDNSEnableCompatible;

	internal Button btnImportDefConfig4SingboxCompatible;

	internal ComboBox cmbdomainStrategy4OutCompatible;

	internal ComboBox cmbdomainDNSAddress2Compatible;

	internal TextBox txtnormalDNS2Compatible;

	internal TextBox txttunDNS2Compatible;

	private bool _contentLoaded;

	public DNSSettingWindow()
	{
		InitializeComponent();
		_config = AppManager.Instance.Config;
		((ItemsControl)cmbDirectDNSStrategy).ItemsSource = Global.DomainStrategy;
		((ItemsControl)cmbRemoteDNSStrategy).ItemsSource = Global.DomainStrategy;
		((ItemsControl)cmbProxyDialDNSStrategy).ItemsSource = Global.DomainStrategy;
		((ItemsControl)cmbDirectDNS).ItemsSource = Global.DomainDirectDNSAddress;
		((ItemsControl)cmbRemoteDNS).ItemsSource = Global.DomainRemoteDNSAddress;
		((ItemsControl)cmbBootstrapDNS).ItemsSource = Global.DomainPureIPDNSAddress;
		((ItemsControl)cmbFakeIPRange).ItemsSource = Global.FakeIPRanges;
		((ItemsControl)cmbDirectExpectedIPs).ItemsSource = Global.ExpectedIPs;
		((ItemsControl)cmbdomainStrategy4FreedomCompatible).ItemsSource = Global.DomainStrategy;
		((ItemsControl)cmbdomainStrategy4OutCompatible).ItemsSource = Global.DomainStrategies4Sbox;
		((ItemsControl)cmbdomainDNSAddressCompatible).ItemsSource = Global.DomainPureIPDNSAddress;
		((ItemsControl)cmbdomainDNSAddress2Compatible).ItemsSource = Global.DomainPureIPDNSAddress;
		this.WhenActivated<DNSSettingWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.UseSystemHosts, (DNSSettingWindow v) => v.togUseSystemHosts.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.AddCommonHosts, (DNSSettingWindow v) => v.togAddCommonHosts.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.FakeIP, (DNSSettingWindow v) => v.togFakeIP.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.FakeIPRange, (DNSSettingWindow v) => v.cmbFakeIPRange.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.BlockBindingQuery, (DNSSettingWindow v) => v.togBlockBindingQuery.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.BlockAAAAQuery, (DNSSettingWindow v) => v.togBlockAAAAQuery.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.DirectDNS, (DNSSettingWindow v) => v.cmbDirectDNS.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.RemoteDNS, (DNSSettingWindow v) => v.cmbRemoteDNS.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.BootstrapDNS, (DNSSettingWindow v) => v.cmbBootstrapDNS.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.Strategy4Freedom, (DNSSettingWindow v) => ((Selector)v.cmbDirectDNSStrategy).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.Strategy4Proxy, (DNSSettingWindow v) => ((Selector)v.cmbRemoteDNSStrategy).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.Strategy4ProxyDial, (DNSSettingWindow v) => ((Selector)v.cmbProxyDialDNSStrategy).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.Hosts, (DNSSettingWindow v) => v.txtHosts.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.DirectExpectedIPs, (DNSSettingWindow v) => v.cmbDirectExpectedIPs.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.ParallelQuery, (DNSSettingWindow v) => v.togParallelQuery.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.ServeStale, (DNSSettingWindow v) => v.togServeStale.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.EnableHappyEyeballs, (DNSSettingWindow v) => v.togEnableHappyEyeballs.IsChecked).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (DNSSettingViewModel vm) => vm.SaveCmd, (DNSSettingWindow v) => v.btnSave).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.RayCustomDNSEnableCompatible, (DNSSettingWindow v) => v.togRayCustomDNSEnableCompatible.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.SBCustomDNSEnableCompatible, (DNSSettingWindow v) => v.togSBCustomDNSEnableCompatible.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.UseSystemHostsCompatible, (DNSSettingWindow v) => v.togUseSystemHostsCompatible.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.DomainStrategy4FreedomCompatible, (DNSSettingWindow v) => v.cmbdomainStrategy4FreedomCompatible.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.DomainDNSAddressCompatible, (DNSSettingWindow v) => v.cmbdomainDNSAddressCompatible.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.NormalDNSCompatible, (DNSSettingWindow v) => v.txtnormalDNSCompatible.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.TunDNSCompatible, (DNSSettingWindow v) => v.txttunDNSCompatible.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.DomainStrategy4Freedom2Compatible, (DNSSettingWindow v) => v.cmbdomainStrategy4OutCompatible.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.DomainDNSAddress2Compatible, (DNSSettingWindow v) => v.cmbdomainDNSAddress2Compatible.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.NormalDNS2Compatible, (DNSSettingWindow v) => v.txtnormalDNS2Compatible.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.TunDNS2Compatible, (DNSSettingWindow v) => v.txttunDNS2Compatible.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (DNSSettingViewModel vm) => vm.ImportDefConfig4V2rayCompatibleCmd, (DNSSettingWindow v) => v.btnImportDefConfig4V2rayCompatible).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (DNSSettingViewModel vm) => vm.ImportDefConfig4SingboxCompatibleCmd, (DNSSettingWindow v) => v.btnImportDefConfig4SingboxCompatible).DisposeWith(disposables);
			(from b in this.WhenAnyValue((DNSSettingWindow x) => x.ViewModel.IsSimpleDNSEnabled)
				select b ? ((Visibility)2) : ((Visibility)0)).BindTo(this, (DNSSettingWindow x) => ((UIElement)x.txtBasicDNSSettingsInvalid).Visibility).DisposeWith(disposables);
			(from b in this.WhenAnyValue((DNSSettingWindow x) => x.ViewModel.IsSimpleDNSEnabled)
				select b ? ((Visibility)2) : ((Visibility)0)).BindTo(this, (DNSSettingWindow x) => ((UIElement)x.txtAdvancedDNSSettingsInvalid).Visibility).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.IsSimpleDNSEnabled, (DNSSettingWindow v) => ((UIElement)v.gridBasicDNSSettings).IsEnabled).DisposeWith(disposables);
			this.Bind(base.ViewModel, (DNSSettingViewModel vm) => vm.IsSimpleDNSEnabled, (DNSSettingWindow v) => ((UIElement)v.gridAdvancedDNSSettings).IsEnabled).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private void linkDnsObjectDoc_Click(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart("https://xtls.github.io/config/dns.html#dnsobject");
	}

	private void linkDnsSingboxObjectDoc_Click(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart("https://sing-box.sagernet.org/zh/configuration/dns/");
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/dnssettingwindow.xaml", UriKind.Relative);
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
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Expected O, but got Unknown
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Expected O, but got Unknown
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Expected O, but got Unknown
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Expected O, but got Unknown
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Expected O, but got Unknown
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Expected O, but got Unknown
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Expected O, but got Unknown
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Expected O, but got Unknown
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Expected O, but got Unknown
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Expected O, but got Unknown
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Expected O, but got Unknown
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Expected O, but got Unknown
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Expected O, but got Unknown
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Expected O, but got Unknown
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Expected O, but got Unknown
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Expected O, but got Unknown
		//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Expected O, but got Unknown
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Expected O, but got Unknown
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Expected O, but got Unknown
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Expected O, but got Unknown
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Expected O, but got Unknown
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Expected O, but got Unknown
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Expected O, but got Unknown
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_0242: Expected O, but got Unknown
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Expected O, but got Unknown
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Expected O, but got Unknown
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Expected O, but got Unknown
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Expected O, but got Unknown
		//IL_0284: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Expected O, but got Unknown
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Expected O, but got Unknown
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			btnSave = (Button)target;
			break;
		case 2:
			btnCancel = (Button)target;
			break;
		case 3:
			gridBasicDNSSettings = (Grid)target;
			break;
		case 4:
			txtBasicDNSSettingsInvalid = (TextBlock)target;
			break;
		case 5:
			cmbDirectDNS = (ComboBox)target;
			break;
		case 6:
			cmbRemoteDNS = (ComboBox)target;
			break;
		case 7:
			cmbBootstrapDNS = (ComboBox)target;
			break;
		case 8:
			cmbDirectDNSStrategy = (ComboBox)target;
			break;
		case 9:
			cmbRemoteDNSStrategy = (ComboBox)target;
			break;
		case 10:
			cmbProxyDialDNSStrategy = (ComboBox)target;
			break;
		case 11:
			togParallelQuery = (ToggleButton)target;
			break;
		case 12:
			togServeStale = (ToggleButton)target;
			break;
		case 13:
			togEnableHappyEyeballs = (ToggleButton)target;
			break;
		case 14:
			gridAdvancedDNSSettings = (Grid)target;
			break;
		case 15:
			txtAdvancedDNSSettingsInvalid = (TextBlock)target;
			break;
		case 16:
			togUseSystemHosts = (ToggleButton)target;
			break;
		case 17:
			togAddCommonHosts = (ToggleButton)target;
			break;
		case 18:
			togFakeIP = (ToggleButton)target;
			break;
		case 19:
			cmbFakeIPRange = (ComboBox)target;
			break;
		case 20:
			togBlockBindingQuery = (ToggleButton)target;
			break;
		case 21:
			togBlockAAAAQuery = (ToggleButton)target;
			break;
		case 22:
			cmbDirectExpectedIPs = (ComboBox)target;
			break;
		case 23:
			txtHosts = (TextBox)target;
			break;
		case 24:
			togRayCustomDNSEnableCompatible = (ToggleButton)target;
			break;
		case 25:
			((Hyperlink)target).Click += new RoutedEventHandler(linkDnsObjectDoc_Click);
			break;
		case 26:
			btnImportDefConfig4V2rayCompatible = (Button)target;
			break;
		case 27:
			togUseSystemHostsCompatible = (ToggleButton)target;
			break;
		case 28:
			cmbdomainStrategy4FreedomCompatible = (ComboBox)target;
			break;
		case 29:
			cmbdomainDNSAddressCompatible = (ComboBox)target;
			break;
		case 30:
			txtnormalDNSCompatible = (TextBox)target;
			break;
		case 31:
			txttunDNSCompatible = (TextBox)target;
			break;
		case 32:
			togSBCustomDNSEnableCompatible = (ToggleButton)target;
			break;
		case 33:
			((Hyperlink)target).Click += new RoutedEventHandler(linkDnsSingboxObjectDoc_Click);
			break;
		case 34:
			btnImportDefConfig4SingboxCompatible = (Button)target;
			break;
		case 35:
			cmbdomainStrategy4OutCompatible = (ComboBox)target;
			break;
		case 36:
			cmbdomainDNSAddress2Compatible = (ComboBox)target;
			break;
		case 37:
			txtnormalDNS2Compatible = (TextBox)target;
			break;
		case 38:
			txttunDNS2Compatible = (TextBox)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
