using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class OptionSettingWindow : WindowBase<OptionSettingViewModel>, IComponentConnector
{
	private static Config _config;

	internal Button btnSave;

	internal Button btnCancel;

	internal TextBox txtlocalPort;

	internal ToggleButton togSecondLocalPortEnabled;

	internal ToggleButton togudpEnabled;

	internal ToggleButton togsniffingEnabled;

	internal ListBox clbdestOverride;

	internal ToggleButton togrouteOnly;

	internal ToggleButton togAllowLANConn;

	internal ToggleButton togNewPort4LAN;

	internal TextBox txtuser;

	internal TextBox txtpass;

	internal ToggleButton toglogEnabled;

	internal ComboBox cmbloglevel;

	internal ComboBox cmbdefFingerprint;

	internal ComboBox cmbdefUserAgent;

	internal ComboBox cmbmux4SboxProtocol;

	internal ToggleButton togenableCacheFile4Sbox;

	internal TextBox txtUpMbps;

	internal TextBox txtDownMbps;

	internal ToggleButton togenableFragment;

	internal ComboBox cmbFragmentPackets;

	internal TextBox txtFragmentLengths;

	internal TextBox txtFragmentDelays;

	internal TextBox txtFragmentMaxSplit;

	internal ToggleButton togenableFinalFragment;

	internal TextBox txtbindInterface;

	internal TextBox txtsendThrough;

	internal TextBox txtmux4RayConcurrency;

	internal TextBox txtmux4RayXudpConcurrency;

	internal ComboBox cmbmux4RayXudpProxyUDP443;

	internal ToggleButton togAutoRun;

	internal ToggleButton togEnableStatistics;

	internal ToggleButton togDisplayRealTimeSpeed;

	internal ToggleButton togKeepOlderDedupl;

	internal ToggleButton togEnableAutoAdjustMainLvColWidth;

	internal ToggleButton togAutoHideStartup;

	internal ToggleButton togEnableDragDropSort;

	internal ToggleButton togDoubleClick2Activate;

	internal ToggleButton togEnableHWA;

	internal ComboBox cmbRootCertificateProvider;

	internal TextBox txtautoUpdateInterval;

	internal TextBox txttrayMenuServersLimit;

	internal ComboBox cmbcurrentFontFamily;

	internal ComboBox cmbMixedConcurrencyCount;

	internal ComboBox cmbSpeedTestTimeout;

	internal ComboBox cmbSpeedTestUrl;

	internal ComboBox cmbSpeedPingTestUrl;

	internal ComboBox cmbUdpTestTarget;

	internal ComboBox cmbIPAPIUrl;

	internal ComboBox cmbSubConvertUrl;

	internal ComboBox cmbMainGirdOrientation;

	internal ComboBox cmbGetFilesSourceUrl;

	internal ComboBox cmbSrsFilesSourceUrl;

	internal ComboBox cmbRoutingRulesSourceUrl;

	internal ToggleButton tognotProxyLocalAddress;

	internal ComboBox cmbsystemProxyAdvancedProtocol;

	internal TextBox txtCustomSystemProxyPacPath;

	internal Button btnBrowseCustomSystemProxyPacPath;

	internal TextBox txtsystemProxyExceptions;

	internal ToggleButton togAutoRoute;

	internal ToggleButton togStrictRoute;

	internal ComboBox cmbStack;

	internal ComboBox cmbMtu;

	internal ComboBox cmbIcmpRoutingPolicy;

	internal ToggleButton togEnableIPv6Address;

	internal ToggleButton togEnableLegacyProtect;

	internal TextBox txtRouteExcludeAddress;

	internal ComboBox cmbIpv4Address;

	internal ComboBox cmbIpv6Address;

	internal ComboBox cmbCoreType1;

	internal ComboBox cmbCoreType2;

	internal ComboBox cmbCoreType3;

	internal ComboBox cmbCoreType4;

	internal ComboBox cmbCoreType5;

	internal ComboBox cmbCoreType6;

	internal ComboBox cmbCoreType7;

	internal ComboBox cmbCoreType9;

	internal ComboBox cmbCoreType14;

	private bool _contentLoaded;

	public OptionSettingWindow()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected O, but got Unknown
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Expected O, but got Unknown
		InitializeComponent();
		_config = AppManager.Instance.Config;
		((Selector)clbdestOverride).SelectionChanged += new SelectionChangedEventHandler(ClbdestOverride_SelectionChanged);
		((ButtonBase)btnBrowseCustomSystemProxyPacPath).Click += new RoutedEventHandler(BtnBrowseCustomSystemProxyPacPath_Click);
		((ItemsControl)clbdestOverride).ItemsSource = Global.destOverrideProtocols;
		_config.Inbound.First().DestOverride?.ForEach(delegate(string it)
		{
			clbdestOverride.SelectedItems.Add(it);
		});
		((ItemsControl)cmbsystemProxyAdvancedProtocol).ItemsSource = Global.IEProxyProtocols;
		((ItemsControl)cmbloglevel).ItemsSource = Global.LogLevels;
		((ItemsControl)cmbdefFingerprint).ItemsSource = Global.Fingerprints;
		((ItemsControl)cmbdefUserAgent).ItemsSource = Global.UserAgent;
		((ItemsControl)cmbmux4SboxProtocol).ItemsSource = Global.SingboxMuxs;
		((ItemsControl)cmbmux4RayXudpProxyUDP443).ItemsSource = new string[2] { "reject", "skip" };
		((ItemsControl)cmbMtu).ItemsSource = Global.TunMtus;
		((ItemsControl)cmbStack).ItemsSource = Global.TunStacks;
		((ItemsControl)cmbIcmpRoutingPolicy).ItemsSource = Global.TunIcmpRoutingPolicies;
		((ItemsControl)cmbIpv4Address).ItemsSource = Global.TunIPv4Address;
		((ItemsControl)cmbIpv6Address).ItemsSource = Global.TunIPv6Address;
		((ItemsControl)cmbFragmentPackets).ItemsSource = Global.FragmentPacketsOptions;
		((ItemsControl)cmbCoreType1).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbCoreType2).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbCoreType3).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbCoreType4).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbCoreType5).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbCoreType6).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbCoreType7).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbCoreType9).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbCoreType14).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbMixedConcurrencyCount).ItemsSource = Enumerable.Range(10, 20).ToList();
		((ItemsControl)cmbSpeedTestTimeout).ItemsSource = (from i in Enumerable.Range(2, 5)
			select checked(i * 5)).ToList();
		((ItemsControl)cmbSpeedTestUrl).ItemsSource = Global.SpeedTestUrls;
		((ItemsControl)cmbSpeedPingTestUrl).ItemsSource = Global.SpeedPingTestUrls;
		((ItemsControl)cmbUdpTestTarget).ItemsSource = Global.UdpTestTargets;
		((ItemsControl)cmbSubConvertUrl).ItemsSource = Global.SubConvertUrls;
		((ItemsControl)cmbGetFilesSourceUrl).ItemsSource = Global.GeoFilesSources;
		((ItemsControl)cmbSrsFilesSourceUrl).ItemsSource = Global.SingboxRulesetSources;
		((ItemsControl)cmbRoutingRulesSourceUrl).ItemsSource = Global.RoutingRulesSources;
		((ItemsControl)cmbIPAPIUrl).ItemsSource = Global.IPAPIUrls;
		((ItemsControl)cmbRootCertificateProvider).ItemsSource = Global.RootCertProviders;
		((ItemsControl)cmbMainGirdOrientation).ItemsSource = Utils.GetEnumNames<EGirdOrientation>();
		InitSettingFont();
		this.WhenActivated<OptionSettingWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.LocalPort, (OptionSettingWindow v) => v.txtlocalPort.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SecondLocalPortEnabled, (OptionSettingWindow v) => v.togSecondLocalPortEnabled.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.UdpEnabled, (OptionSettingWindow v) => v.togudpEnabled.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SniffingEnabled, (OptionSettingWindow v) => v.togsniffingEnabled.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.RouteOnly, (OptionSettingWindow v) => v.togrouteOnly.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.AllowLANConn, (OptionSettingWindow v) => v.togAllowLANConn.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.NewPort4LAN, (OptionSettingWindow v) => v.togNewPort4LAN.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.NewPort4LAN, (OptionSettingWindow v) => ((UIElement)v.txtuser).IsEnabled).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.NewPort4LAN, (OptionSettingWindow v) => ((UIElement)v.txtpass).IsEnabled).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.User, (OptionSettingWindow v) => v.txtuser.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.Pass, (OptionSettingWindow v) => v.txtpass.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.LogEnabled, (OptionSettingWindow v) => v.toglogEnabled.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.Loglevel, (OptionSettingWindow v) => v.cmbloglevel.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.DefFingerprint, (OptionSettingWindow v) => v.cmbdefFingerprint.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.DefUserAgent, (OptionSettingWindow v) => v.cmbdefUserAgent.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SendThrough, (OptionSettingWindow v) => v.txtsendThrough.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.BindInterface, (OptionSettingWindow v) => v.txtbindInterface.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.Mux4RayConcurrency, (OptionSettingWindow v) => v.txtmux4RayConcurrency.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.Mux4RayXudpConcurrency, (OptionSettingWindow v) => v.txtmux4RayXudpConcurrency.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.Mux4RayXudpProxyUDP443, (OptionSettingWindow v) => v.cmbmux4RayXudpProxyUDP443.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.Mux4SboxProtocol, (OptionSettingWindow v) => v.cmbmux4SboxProtocol.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.EnableCacheFile4Sbox, (OptionSettingWindow v) => v.togenableCacheFile4Sbox.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.HyUpMbps, (OptionSettingWindow v) => v.txtUpMbps.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.HyDownMbps, (OptionSettingWindow v) => v.txtDownMbps.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.EnableFragment, (OptionSettingWindow v) => v.togenableFragment.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.EnableFinalFragment, (OptionSettingWindow v) => v.togenableFinalFragment.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.FragmentPackets, (OptionSettingWindow v) => v.cmbFragmentPackets.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.FragmentLengths, (OptionSettingWindow v) => v.txtFragmentLengths.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.FragmentDelays, (OptionSettingWindow v) => v.txtFragmentDelays.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.FragmentMaxSplit, (OptionSettingWindow v) => v.txtFragmentMaxSplit.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.AutoRun, (OptionSettingWindow v) => v.togAutoRun.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.EnableStatistics, (OptionSettingWindow v) => v.togEnableStatistics.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.DisplayRealTimeSpeed, (OptionSettingWindow v) => v.togDisplayRealTimeSpeed.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.KeepOlderDedupl, (OptionSettingWindow v) => v.togKeepOlderDedupl.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.EnableAutoAdjustMainLvColWidth, (OptionSettingWindow v) => v.togEnableAutoAdjustMainLvColWidth.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.AutoHideStartup, (OptionSettingWindow v) => v.togAutoHideStartup.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.EnableDragDropSort, (OptionSettingWindow v) => v.togEnableDragDropSort.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.DoubleClick2Activate, (OptionSettingWindow v) => v.togDoubleClick2Activate.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.AutoUpdateInterval, (OptionSettingWindow v) => v.txtautoUpdateInterval.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TrayMenuServersLimit, (OptionSettingWindow v) => v.txttrayMenuServersLimit.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CurrentFontFamily, (OptionSettingWindow v) => v.cmbcurrentFontFamily.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SpeedTestTimeout, (OptionSettingWindow v) => v.cmbSpeedTestTimeout.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SpeedTestUrl, (OptionSettingWindow v) => v.cmbSpeedTestUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SpeedPingTestUrl, (OptionSettingWindow v) => v.cmbSpeedPingTestUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.UdpTestTarget, (OptionSettingWindow v) => v.cmbUdpTestTarget.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.MixedConcurrencyCount, (OptionSettingWindow v) => v.cmbMixedConcurrencyCount.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.EnableHWA, (OptionSettingWindow v) => v.togEnableHWA.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SubConvertUrl, (OptionSettingWindow v) => v.cmbSubConvertUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.MainGirdOrientation, (OptionSettingWindow v) => ((Selector)v.cmbMainGirdOrientation).SelectedIndex).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.GeoFileSourceUrl, (OptionSettingWindow v) => v.cmbGetFilesSourceUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SrsFileSourceUrl, (OptionSettingWindow v) => v.cmbSrsFilesSourceUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.RoutingRulesSourceUrl, (OptionSettingWindow v) => v.cmbRoutingRulesSourceUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.IPAPIUrl, (OptionSettingWindow v) => v.cmbIPAPIUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.RootCertProvider, (OptionSettingWindow v) => v.cmbRootCertificateProvider.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.NotProxyLocalAddress, (OptionSettingWindow v) => v.tognotProxyLocalAddress.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SystemProxyAdvancedProtocol, (OptionSettingWindow v) => v.cmbsystemProxyAdvancedProtocol.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.SystemProxyExceptions, (OptionSettingWindow v) => v.txtsystemProxyExceptions.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CustomSystemProxyPacPath, (OptionSettingWindow v) => v.txtCustomSystemProxyPacPath.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunAutoRoute, (OptionSettingWindow v) => v.togAutoRoute.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunStrictRoute, (OptionSettingWindow v) => v.togStrictRoute.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunStack, (OptionSettingWindow v) => v.cmbStack.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunMtu, (OptionSettingWindow v) => v.cmbMtu.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunEnableIPv6Address, (OptionSettingWindow v) => v.togEnableIPv6Address.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunIcmpRouting, (OptionSettingWindow v) => v.cmbIcmpRoutingPolicy.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunEnableLegacyProtect, (OptionSettingWindow v) => v.togEnableLegacyProtect.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunRouteExcludeAddress, (OptionSettingWindow v) => v.txtRouteExcludeAddress.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunIPv4Address, (OptionSettingWindow v) => v.cmbIpv4Address.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.TunIPv6Address, (OptionSettingWindow v) => v.cmbIpv6Address.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType1, (OptionSettingWindow v) => v.cmbCoreType1.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType2, (OptionSettingWindow v) => v.cmbCoreType2.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType3, (OptionSettingWindow v) => v.cmbCoreType3.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType4, (OptionSettingWindow v) => v.cmbCoreType4.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType5, (OptionSettingWindow v) => v.cmbCoreType5.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType6, (OptionSettingWindow v) => v.cmbCoreType6.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType7, (OptionSettingWindow v) => v.cmbCoreType7.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType9, (OptionSettingWindow v) => v.cmbCoreType9.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (OptionSettingViewModel vm) => vm.CoreType14, (OptionSettingWindow v) => v.cmbCoreType14.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (OptionSettingViewModel vm) => vm.SaveCmd, (OptionSettingWindow v) => v.btnSave).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private async Task InitSettingFont()
	{
		List<string> source = await GetFonts(Utils.GetFontsPath());
		((ItemsControl)cmbcurrentFontFamily).ItemsSource = source.AppendEmpty();
	}

	private async Task<List<string>> GetFonts(string path)
	{
		List<string> list = new List<string>();
		try
		{
			string[] obj = new string[2] { "*.ttf", "*.ttc" };
			List<string> list2 = new List<string>();
			string[] array = obj;
			foreach (string searchPattern in array)
			{
				list2.AddRange(Directory.GetFiles(path, searchPattern));
			}
			string name = ((_config.UiItem.CurrentLanguage == Global.Languages.First()) ? "zh-cn" : "en-us");
			string name2 = "en-us";
			GlyphTypeface val = default(GlyphTypeface);
			foreach (string item in list2)
			{
				foreach (FontFamily fontFamily in Fonts.GetFontFamilies(Utils.GetFontsPath(item)))
				{
					foreach (Typeface typeface in fontFamily.GetTypefaces())
					{
						typeface.TryGetGlyphTypeface(ref val);
						string text = val.Win32FamilyNames[new CultureInfo(name)];
						if (text.IsNullOrEmpty())
						{
							text = val.Win32FamilyNames[new CultureInfo(name2)];
							if (text.IsNullOrEmpty())
							{
								continue;
							}
						}
						list.Add(text);
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog("GetFonts", ex);
		}
		return await Task.FromResult(list.OrderBy((string t) => t).ToList());
	}

	private void ClbdestOverride_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.DestOverride = clbdestOverride.SelectedItems.Cast<string>().ToList();
		}
	}

	private void BtnBrowseCustomSystemProxyPacPath_Click(object sender, RoutedEventArgs e)
	{
		if (UI.OpenFileDialog(out string fileName, "Txt|*.txt|All|*.*") == true)
		{
			txtCustomSystemProxyPacPath.Text = fileName;
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/optionsettingwindow.xaml", UriKind.Relative);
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
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Expected O, but got Unknown
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Expected O, but got Unknown
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Expected O, but got Unknown
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Expected O, but got Unknown
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Expected O, but got Unknown
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Expected O, but got Unknown
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Expected O, but got Unknown
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Expected O, but got Unknown
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Expected O, but got Unknown
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Expected O, but got Unknown
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Expected O, but got Unknown
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Expected O, but got Unknown
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Expected O, but got Unknown
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Expected O, but got Unknown
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Expected O, but got Unknown
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Expected O, but got Unknown
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Expected O, but got Unknown
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_0232: Expected O, but got Unknown
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Expected O, but got Unknown
		//IL_0242: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Expected O, but got Unknown
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Expected O, but got Unknown
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Expected O, but got Unknown
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Expected O, but got Unknown
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Expected O, but got Unknown
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Expected O, but got Unknown
		//IL_0290: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Expected O, but got Unknown
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Expected O, but got Unknown
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Expected O, but got Unknown
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Expected O, but got Unknown
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Expected O, but got Unknown
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02db: Expected O, but got Unknown
		//IL_02de: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e8: Expected O, but got Unknown
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Expected O, but got Unknown
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Expected O, but got Unknown
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Expected O, but got Unknown
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_031c: Expected O, but got Unknown
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0329: Expected O, but got Unknown
		//IL_032c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0336: Expected O, but got Unknown
		//IL_0339: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Expected O, but got Unknown
		//IL_0346: Unknown result type (might be due to invalid IL or missing references)
		//IL_0350: Expected O, but got Unknown
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_035d: Expected O, but got Unknown
		//IL_0360: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Expected O, but got Unknown
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0377: Expected O, but got Unknown
		//IL_037a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Expected O, but got Unknown
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_0391: Expected O, but got Unknown
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_039e: Expected O, but got Unknown
		//IL_03a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ab: Expected O, but got Unknown
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b8: Expected O, but got Unknown
		//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c5: Expected O, but got Unknown
		//IL_03c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d2: Expected O, but got Unknown
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03df: Expected O, but got Unknown
		//IL_03e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ec: Expected O, but got Unknown
		//IL_03ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f9: Expected O, but got Unknown
		//IL_03fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Expected O, but got Unknown
		//IL_0409: Unknown result type (might be due to invalid IL or missing references)
		//IL_0413: Expected O, but got Unknown
		//IL_0416: Unknown result type (might be due to invalid IL or missing references)
		//IL_0420: Expected O, but got Unknown
		//IL_0423: Unknown result type (might be due to invalid IL or missing references)
		//IL_042d: Expected O, but got Unknown
		//IL_0430: Unknown result type (might be due to invalid IL or missing references)
		//IL_043a: Expected O, but got Unknown
		//IL_043d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0447: Expected O, but got Unknown
		//IL_044a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0454: Expected O, but got Unknown
		//IL_0457: Unknown result type (might be due to invalid IL or missing references)
		//IL_0461: Expected O, but got Unknown
		//IL_0464: Unknown result type (might be due to invalid IL or missing references)
		//IL_046e: Expected O, but got Unknown
		//IL_0471: Unknown result type (might be due to invalid IL or missing references)
		//IL_047b: Expected O, but got Unknown
		//IL_047e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0488: Expected O, but got Unknown
		//IL_048b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0495: Expected O, but got Unknown
		//IL_0498: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a2: Expected O, but got Unknown
		//IL_04a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04af: Expected O, but got Unknown
		//IL_04b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bc: Expected O, but got Unknown
		//IL_04bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Expected O, but got Unknown
		//IL_04cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d6: Expected O, but got Unknown
		//IL_04d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e3: Expected O, but got Unknown
		//IL_04e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f0: Expected O, but got Unknown
		//IL_04f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fd: Expected O, but got Unknown
		//IL_0500: Unknown result type (might be due to invalid IL or missing references)
		//IL_050a: Expected O, but got Unknown
		//IL_050d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Expected O, but got Unknown
		//IL_051a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0524: Expected O, but got Unknown
		//IL_0527: Unknown result type (might be due to invalid IL or missing references)
		//IL_0531: Expected O, but got Unknown
		//IL_0534: Unknown result type (might be due to invalid IL or missing references)
		//IL_053e: Expected O, but got Unknown
		//IL_0541: Unknown result type (might be due to invalid IL or missing references)
		//IL_054b: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			btnSave = (Button)target;
			break;
		case 2:
			btnCancel = (Button)target;
			break;
		case 3:
			txtlocalPort = (TextBox)target;
			break;
		case 4:
			togSecondLocalPortEnabled = (ToggleButton)target;
			break;
		case 5:
			togudpEnabled = (ToggleButton)target;
			break;
		case 6:
			togsniffingEnabled = (ToggleButton)target;
			break;
		case 7:
			clbdestOverride = (ListBox)target;
			break;
		case 8:
			togrouteOnly = (ToggleButton)target;
			break;
		case 9:
			togAllowLANConn = (ToggleButton)target;
			break;
		case 10:
			togNewPort4LAN = (ToggleButton)target;
			break;
		case 11:
			txtuser = (TextBox)target;
			break;
		case 12:
			txtpass = (TextBox)target;
			break;
		case 13:
			toglogEnabled = (ToggleButton)target;
			break;
		case 14:
			cmbloglevel = (ComboBox)target;
			break;
		case 15:
			cmbdefFingerprint = (ComboBox)target;
			break;
		case 16:
			cmbdefUserAgent = (ComboBox)target;
			break;
		case 17:
			cmbmux4SboxProtocol = (ComboBox)target;
			break;
		case 18:
			togenableCacheFile4Sbox = (ToggleButton)target;
			break;
		case 19:
			txtUpMbps = (TextBox)target;
			break;
		case 20:
			txtDownMbps = (TextBox)target;
			break;
		case 21:
			togenableFragment = (ToggleButton)target;
			break;
		case 22:
			cmbFragmentPackets = (ComboBox)target;
			break;
		case 23:
			txtFragmentLengths = (TextBox)target;
			break;
		case 24:
			txtFragmentDelays = (TextBox)target;
			break;
		case 25:
			txtFragmentMaxSplit = (TextBox)target;
			break;
		case 26:
			togenableFinalFragment = (ToggleButton)target;
			break;
		case 27:
			txtbindInterface = (TextBox)target;
			break;
		case 28:
			txtsendThrough = (TextBox)target;
			break;
		case 29:
			txtmux4RayConcurrency = (TextBox)target;
			break;
		case 30:
			txtmux4RayXudpConcurrency = (TextBox)target;
			break;
		case 31:
			cmbmux4RayXudpProxyUDP443 = (ComboBox)target;
			break;
		case 32:
			togAutoRun = (ToggleButton)target;
			break;
		case 33:
			togEnableStatistics = (ToggleButton)target;
			break;
		case 34:
			togDisplayRealTimeSpeed = (ToggleButton)target;
			break;
		case 35:
			togKeepOlderDedupl = (ToggleButton)target;
			break;
		case 36:
			togEnableAutoAdjustMainLvColWidth = (ToggleButton)target;
			break;
		case 37:
			togAutoHideStartup = (ToggleButton)target;
			break;
		case 38:
			togEnableDragDropSort = (ToggleButton)target;
			break;
		case 39:
			togDoubleClick2Activate = (ToggleButton)target;
			break;
		case 40:
			togEnableHWA = (ToggleButton)target;
			break;
		case 41:
			cmbRootCertificateProvider = (ComboBox)target;
			break;
		case 42:
			txtautoUpdateInterval = (TextBox)target;
			break;
		case 43:
			txttrayMenuServersLimit = (TextBox)target;
			break;
		case 44:
			cmbcurrentFontFamily = (ComboBox)target;
			break;
		case 45:
			cmbMixedConcurrencyCount = (ComboBox)target;
			break;
		case 46:
			cmbSpeedTestTimeout = (ComboBox)target;
			break;
		case 47:
			cmbSpeedTestUrl = (ComboBox)target;
			break;
		case 48:
			cmbSpeedPingTestUrl = (ComboBox)target;
			break;
		case 49:
			cmbUdpTestTarget = (ComboBox)target;
			break;
		case 50:
			cmbIPAPIUrl = (ComboBox)target;
			break;
		case 51:
			cmbSubConvertUrl = (ComboBox)target;
			break;
		case 52:
			cmbMainGirdOrientation = (ComboBox)target;
			break;
		case 53:
			cmbGetFilesSourceUrl = (ComboBox)target;
			break;
		case 54:
			cmbSrsFilesSourceUrl = (ComboBox)target;
			break;
		case 55:
			cmbRoutingRulesSourceUrl = (ComboBox)target;
			break;
		case 56:
			tognotProxyLocalAddress = (ToggleButton)target;
			break;
		case 57:
			cmbsystemProxyAdvancedProtocol = (ComboBox)target;
			break;
		case 58:
			txtCustomSystemProxyPacPath = (TextBox)target;
			break;
		case 59:
			btnBrowseCustomSystemProxyPacPath = (Button)target;
			break;
		case 60:
			txtsystemProxyExceptions = (TextBox)target;
			break;
		case 61:
			togAutoRoute = (ToggleButton)target;
			break;
		case 62:
			togStrictRoute = (ToggleButton)target;
			break;
		case 63:
			cmbStack = (ComboBox)target;
			break;
		case 64:
			cmbMtu = (ComboBox)target;
			break;
		case 65:
			cmbIcmpRoutingPolicy = (ComboBox)target;
			break;
		case 66:
			togEnableIPv6Address = (ToggleButton)target;
			break;
		case 67:
			togEnableLegacyProtect = (ToggleButton)target;
			break;
		case 68:
			txtRouteExcludeAddress = (TextBox)target;
			break;
		case 69:
			cmbIpv4Address = (ComboBox)target;
			break;
		case 70:
			cmbIpv6Address = (ComboBox)target;
			break;
		case 71:
			cmbCoreType1 = (ComboBox)target;
			break;
		case 72:
			cmbCoreType2 = (ComboBox)target;
			break;
		case 73:
			cmbCoreType3 = (ComboBox)target;
			break;
		case 74:
			cmbCoreType4 = (ComboBox)target;
			break;
		case 75:
			cmbCoreType5 = (ComboBox)target;
			break;
		case 76:
			cmbCoreType6 = (ComboBox)target;
			break;
		case 77:
			cmbCoreType7 = (ComboBox)target;
			break;
		case 78:
			cmbCoreType9 = (ComboBox)target;
			break;
		case 79:
			cmbCoreType14 = (ComboBox)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
