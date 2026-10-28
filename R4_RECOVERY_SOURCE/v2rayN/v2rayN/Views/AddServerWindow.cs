using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class AddServerWindow : WindowBase<AddServerViewModel>, IComponentConnector
{
	internal Button btnSave;

	internal Button btnCancel;

	internal ComboBox cmbCoreType;

	internal TextBox txtRemarks;

	internal TextBox txtAddress;

	internal TextBox txtPort;

	internal Grid gridVMess;

	internal TextBox txtId;

	internal Button btnGUID;

	internal TextBox txtAlterId;

	internal ComboBox cmbSecurity;

	internal ToggleButton togmuxEnabled;

	internal Grid gridSs;

	internal TextBox txtId3;

	internal ComboBox cmbSecurity3;

	internal ToggleButton togUotEnabled3;

	internal ToggleButton togmuxEnabled3;

	internal Grid gridSocks;

	internal TextBox txtSecurity4;

	internal TextBox txtId4;

	internal TextBlock tbHttpHeaders;

	internal TextBox txtHttpHeadersJson;

	internal Grid gridVLESS;

	internal TextBox txtId5;

	internal Button btnGUID5;

	internal ComboBox cmbFlow5;

	internal TextBox txtSecurity5;

	internal ToggleButton togmuxEnabled5;

	internal Grid gridTrojan;

	internal TextBox txtId6;

	internal ComboBox cmbFlow6;

	internal ToggleButton togmuxEnabled6;

	internal Grid gridHysteria2;

	internal TextBox txtId7;

	internal TextBox txtPath7;

	internal TextBox txtMinGeckoPacketSize;

	internal TextBox txtMaxGeckoPacketSize;

	internal TextBox txtHy2RealmUrl;

	internal TextBox txtPorts7;

	internal TextBox txtHopInt7;

	internal TextBox txtUpMbps7;

	internal TextBox txtDownMbps7;

	internal Grid gridTuic;

	internal TextBox txtId8;

	internal TextBox txtSecurity8;

	internal ComboBox cmbCongestionControl8;

	internal Grid gridWireguard;

	internal TextBox txtId9;

	internal TextBox txtPublicKey9;

	internal TextBox txtPreSharedKey9;

	internal TextBox txtPath9;

	internal TextBox txtRequestHost9;

	internal TextBox txtShortId9;

	internal TextBox txtDns;

	internal Grid gridAnytls;

	internal TextBox txtId11;

	internal Grid gridNaive;

	internal TextBox txtId12;

	internal TextBox txtSecurity12;

	internal ToggleButton togNaiveQuic12;

	internal ComboBox cmbCongestionControl12;

	internal TextBox txtInsecureConcurrency12;

	internal ToggleButton togUotEnabled12;

	internal Grid gridMasque;

	internal TextBox txtId14;

	internal TextBox txtSecurity14;

	internal TextBox txtPath14;

	internal TextBox txtHeaders14;

	internal Separator sepa2;

	internal Grid gridTransport;

	internal ComboBox cmbNetwork;

	internal Grid gridTransportRaw;

	internal ComboBox cmbHeaderTypeRaw;

	internal Grid gridTransportRawHttp;

	internal TextBox txtRequestHostRaw;

	internal TextBox txtPathRaw;

	internal Grid gridTransportXhttp;

	internal ComboBox cmbHeaderTypeXhttp;

	internal TextBox txtRequestHostXhttp;

	internal TextBox txtPathXhttp;

	internal TextBox txtExtraXhttp;

	internal Grid gridTransportKcp;

	internal ComboBox cmbHeaderTypeKcp;

	internal TextBox txtKcpMtu;

	internal TextBox txtKcpSeed;

	internal Grid gridTransportGrpc;

	internal ComboBox cmbHeaderTypeGrpc;

	internal TextBox txtRequestHostGrpc;

	internal TextBox txtPathGrpc;

	internal Grid gridTransportWs;

	internal TextBox txtRequestHostWs;

	internal TextBox txtPathWs;

	internal Grid gridTransportHttpupgrade;

	internal TextBox txtRequestHostHttpupgrade;

	internal TextBox txtPathHttpupgrade;

	internal Grid gridFinalmask;

	internal TextBox txtFinalmask;

	internal Grid gridTls;

	internal ComboBox cmbStreamSecurity;

	internal Grid gridTlsMore;

	internal TextBox txtSNI;

	internal ComboBox cmbFingerprint;

	internal ComboBox cmbAlpn;

	internal ToggleButton togAllowInsecure;

	internal TextBox txtEchConfigList;

	internal TextBox txtVerifyPeerCertByName;

	internal TextBlock labCertPinning;

	internal Button btnFetchCert;

	internal Button btnFetchCertChain;

	internal TextBox txtCertSha256Pinning;

	internal TextBox txtCert;

	internal Grid gridRealityMore;

	internal TextBox txtSNI2;

	internal ComboBox cmbFingerprint2;

	internal TextBox txtPublicKey;

	internal TextBox txtShortId;

	internal TextBox txtSpiderX;

	internal TextBox txtMldsa65Verify;

	private bool _contentLoaded;

	public AddServerWindow()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected O, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected O, but got Unknown
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected O, but got Unknown
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Expected O, but got Unknown
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Expected O, but got Unknown
		InitializeComponent();
		((FrameworkElement)this).Loaded += new RoutedEventHandler(Window_Loaded);
		((Selector)cmbNetwork).SelectionChanged += new SelectionChangedEventHandler(CmbNetwork_SelectionChanged);
		((Selector)cmbHeaderTypeRaw).SelectionChanged += new SelectionChangedEventHandler(CmbHeaderTypeRaw_SelectionChanged);
		((Selector)cmbStreamSecurity).SelectionChanged += new SelectionChangedEventHandler(CmbStreamSecurity_SelectionChanged);
		((ButtonBase)btnGUID).Click += new RoutedEventHandler(btnGUID_Click);
		((ButtonBase)btnGUID5).Click += new RoutedEventHandler(btnGUID_Click);
		((ItemsControl)cmbCoreType).ItemsSource = Global.CoreTypes.AppendEmpty();
		((ItemsControl)cmbNetwork).ItemsSource = Global.Networks;
		((ItemsControl)cmbHeaderTypeRaw).ItemsSource = new List<string> { "none", "http" };
		List<string> list = new List<string> { "none" };
		list.AddRange(Global.KcpHeaderTypes);
		((ItemsControl)cmbHeaderTypeKcp).ItemsSource = list;
		((ItemsControl)cmbHeaderTypeXhttp).ItemsSource = Global.XhttpMode;
		((ItemsControl)cmbHeaderTypeGrpc).ItemsSource = new List<string> { "gun", "multi" };
		((ItemsControl)cmbFingerprint).ItemsSource = Global.Fingerprints;
		((ItemsControl)cmbFingerprint2).ItemsSource = Global.Fingerprints;
		((ItemsControl)cmbAlpn).ItemsSource = Global.Alpns;
		((UIElement)gridTlsMore).Visibility = (Visibility)2;
		this.WhenActivated<AddServerWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.WhenAnyValue((AddServerWindow v) => v.ViewModel.SelectedSource).KeepNotNull().Subscribe(InitializeData)
				.DisposeWith(disposables);
			SingleReplaceableDisposable configTypeBindings = new SingleReplaceableDisposable();
			configTypeBindings.DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.CoreType, (AddServerWindow v) => v.cmbCoreType.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Remarks, (AddServerWindow v) => v.txtRemarks.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Address, (AddServerWindow v) => v.txtAddress.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Port, (AddServerWindow v) => v.txtPort.Text).DisposeWith(disposables);
			this.WhenAnyValue((AddServerWindow v) => v.ViewModel.SelectedSource.ConfigType).Subscribe(delegate(EConfigType configType)
			{
				MultipleDisposable multipleDisposable = new MultipleDisposable();
				configTypeBindings.Create(multipleDisposable);
				switch (configType)
				{
				case EConfigType.VMess:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.AlterId, (AddServerWindow v) => v.txtAlterId.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.VmessSecurity, (AddServerWindow v) => v.cmbSecurity.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.MuxEnabled, (AddServerWindow v) => v.togmuxEnabled.IsChecked).DisposeWith(multipleDisposable);
					break;
				case EConfigType.Shadowsocks:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId3.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SsMethod, (AddServerWindow v) => v.cmbSecurity3.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Uot, (AddServerWindow v) => v.togUotEnabled3.IsChecked).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.MuxEnabled, (AddServerWindow v) => v.togmuxEnabled3.IsChecked).DisposeWith(multipleDisposable);
					break;
				case EConfigType.SOCKS:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId4.Text).DisposeWith(disposables);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Username, (AddServerWindow v) => v.txtSecurity4.Text).DisposeWith(disposables);
					break;
				case EConfigType.HTTP:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId4.Text).DisposeWith(disposables);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Username, (AddServerWindow v) => v.txtSecurity4.Text).DisposeWith(disposables);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.HttpHeadersJson, (AddServerWindow v) => v.txtHttpHeadersJson.Text).DisposeWith(disposables);
					break;
				case EConfigType.VLESS:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId5.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Flow, (AddServerWindow v) => v.cmbFlow5.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.VlessEncryption, (AddServerWindow v) => v.txtSecurity5.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.MuxEnabled, (AddServerWindow v) => v.togmuxEnabled5.IsChecked).DisposeWith(multipleDisposable);
					break;
				case EConfigType.Trojan:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId6.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Flow, (AddServerWindow v) => v.cmbFlow6.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.MuxEnabled, (AddServerWindow v) => v.togmuxEnabled6.IsChecked).DisposeWith(multipleDisposable);
					break;
				case EConfigType.Hysteria2:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId7.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SalamanderPass, (AddServerWindow v) => v.txtPath7.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Ports, (AddServerWindow v) => v.txtPorts7.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.HopInterval, (AddServerWindow v) => v.txtHopInt7.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.UpMbps, (AddServerWindow v) => v.txtUpMbps7.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.DownMbps, (AddServerWindow v) => v.txtDownMbps7.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Hy2RealmUrl, (AddServerWindow v) => v.txtHy2RealmUrl.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.GeckoMinPacketSize, (AddServerWindow v) => v.txtMinGeckoPacketSize.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.GeckoMaxPacketSize, (AddServerWindow v) => v.txtMaxGeckoPacketSize.Text).DisposeWith(multipleDisposable);
					break;
				case EConfigType.TUIC:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Username, (AddServerWindow v) => v.txtId8.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtSecurity8.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.CongestionControl, (AddServerWindow v) => v.cmbCongestionControl8.Text).DisposeWith(multipleDisposable);
					break;
				case EConfigType.WireGuard:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId9.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.WgPublicKey, (AddServerWindow v) => v.txtPublicKey9.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.WgPresharedKey, (AddServerWindow v) => v.txtPreSharedKey9.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.WgReserved, (AddServerWindow v) => v.txtPath9.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.WgInterfaceAddress, (AddServerWindow v) => v.txtRequestHost9.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.WgMtu, (AddServerWindow v) => v.txtShortId9.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.WgDns, (AddServerWindow v) => v.txtDns.Text).DisposeWith(multipleDisposable);
					break;
				case EConfigType.Anytls:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtId11.Text).DisposeWith(multipleDisposable);
					break;
				case EConfigType.Naive:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Username, (AddServerWindow v) => v.txtId12.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtSecurity12.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.NaiveQuic, (AddServerWindow v) => v.togNaiveQuic12.IsChecked).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.CongestionControl, (AddServerWindow v) => v.cmbCongestionControl12.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.InsecureConcurrency, (AddServerWindow v) => v.txtInsecureConcurrency12.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Uot, (AddServerWindow v) => v.togUotEnabled12.IsChecked).DisposeWith(multipleDisposable);
					break;
				case EConfigType.MASQUE:
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Username, (AddServerWindow v) => v.txtId14.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Password, (AddServerWindow v) => v.txtSecurity14.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.MasquePath, (AddServerWindow v) => v.txtPath14.Text).DisposeWith(multipleDisposable);
					this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.MasqueHeaders, (AddServerWindow v) => v.txtHeaders14.Text).DisposeWith(multipleDisposable);
					break;
				case EConfigType.Custom:
				case EConfigType.Outbound:
					break;
				}
			}).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Network, (AddServerWindow v) => v.cmbNetwork.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.RawHeaderType, (AddServerWindow v) => v.cmbHeaderTypeRaw.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Host, (AddServerWindow v) => v.txtRequestHostRaw.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Path, (AddServerWindow v) => v.txtPathRaw.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.KcpHeaderType, (AddServerWindow v) => v.cmbHeaderTypeKcp.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.KcpSeed, (AddServerWindow v) => v.txtKcpSeed.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.KcpMtu, (AddServerWindow v) => v.txtKcpMtu.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Host, (AddServerWindow v) => v.txtRequestHostWs.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Path, (AddServerWindow v) => v.txtPathWs.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Host, (AddServerWindow v) => v.txtRequestHostHttpupgrade.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Path, (AddServerWindow v) => v.txtPathHttpupgrade.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.XhttpMode, (AddServerWindow v) => v.cmbHeaderTypeXhttp.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Host, (AddServerWindow v) => v.txtRequestHostXhttp.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Path, (AddServerWindow v) => v.txtPathXhttp.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.XhttpExtra, (AddServerWindow v) => v.txtExtraXhttp.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.GrpcMode, (AddServerWindow v) => v.cmbHeaderTypeGrpc.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.GrpcAuthority, (AddServerWindow v) => v.txtRequestHostGrpc.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.GrpcServiceName, (AddServerWindow v) => v.txtPathGrpc.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.StreamSecurity, (AddServerWindow v) => v.cmbStreamSecurity.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Sni, (AddServerWindow v) => v.txtSNI.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.AllowInsecure, (AddServerWindow v) => v.togAllowInsecure.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Fingerprint, (AddServerWindow v) => v.cmbFingerprint.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Alpn, (AddServerWindow v) => v.cmbAlpn.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.CertSha, (AddServerWindow v) => v.txtCertSha256Pinning.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.CertTip, (AddServerWindow v) => v.labCertPinning.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Cert, (AddServerWindow v) => v.txtCert.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.Cert, (AddServerWindow v) => v.txtCert.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.EchConfigList, (AddServerWindow v) => v.txtEchConfigList.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.VerifyPeerCertByName, (AddServerWindow v) => v.txtVerifyPeerCertByName.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Sni, (AddServerWindow v) => v.txtSNI2.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Fingerprint, (AddServerWindow v) => v.cmbFingerprint2.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.PublicKey, (AddServerWindow v) => v.txtPublicKey.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.ShortId, (AddServerWindow v) => v.txtShortId.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.SpiderX, (AddServerWindow v) => v.txtSpiderX.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Mldsa65Verify, (AddServerWindow v) => v.txtMldsa65Verify.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServerViewModel vm) => vm.SelectedSource.Finalmask, (AddServerWindow v) => v.txtFinalmask.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddServerViewModel vm) => vm.FetchCertCmd, (AddServerWindow v) => v.btnFetchCert).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddServerViewModel vm) => vm.FetchCertChainCmd, (AddServerWindow v) => v.btnFetchCertChain).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddServerViewModel vm) => vm.SaveCmd, (AddServerWindow v) => v.btnSave).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private void InitializeData(ProfileItem profileItem)
	{
		((Window)this).Title = $"{profileItem.ConfigType}";
		List<string> list = new List<string>
		{
			string.Empty,
			"tls"
		};
		switch (profileItem.ConfigType)
		{
		case EConfigType.VMess:
			((UIElement)gridVMess).Visibility = (Visibility)0;
			((ItemsControl)cmbSecurity).ItemsSource = Global.VmessSecurities;
			break;
		case EConfigType.Shadowsocks:
			((UIElement)gridSs).Visibility = (Visibility)0;
			((ItemsControl)cmbSecurity3).ItemsSource = AppManager.Instance.GetShadowsocksSecurities(profileItem);
			break;
		case EConfigType.SOCKS:
			((UIElement)gridSocks).Visibility = (Visibility)0;
			break;
		case EConfigType.HTTP:
			((UIElement)gridSocks).Visibility = (Visibility)0;
			((UIElement)tbHttpHeaders).Visibility = (Visibility)0;
			((UIElement)txtHttpHeadersJson).Visibility = (Visibility)0;
			break;
		case EConfigType.VLESS:
			((UIElement)gridVLESS).Visibility = (Visibility)0;
			list.Add("reality");
			((ItemsControl)cmbFlow5).ItemsSource = Global.Flows;
			break;
		case EConfigType.Trojan:
			((UIElement)gridTrojan).Visibility = (Visibility)0;
			list.Add("reality");
			((ItemsControl)cmbFlow6).ItemsSource = Global.Flows;
			break;
		case EConfigType.Hysteria2:
			((UIElement)gridHysteria2).Visibility = (Visibility)0;
			((UIElement)sepa2).Visibility = (Visibility)2;
			((UIElement)gridTransport).Visibility = (Visibility)2;
			((UIElement)cmbFingerprint).IsEnabled = false;
			((UIElement)cmbAlpn).IsEnabled = false;
			break;
		case EConfigType.TUIC:
			((UIElement)gridTuic).Visibility = (Visibility)0;
			((UIElement)sepa2).Visibility = (Visibility)2;
			((UIElement)gridTransport).Visibility = (Visibility)2;
			((UIElement)cmbCoreType).IsEnabled = false;
			((UIElement)cmbFingerprint).IsEnabled = false;
			((UIElement)gridFinalmask).Visibility = (Visibility)2;
			((ItemsControl)cmbCongestionControl8).ItemsSource = Global.TuicCongestionControls;
			break;
		case EConfigType.WireGuard:
			((UIElement)gridWireguard).Visibility = (Visibility)0;
			((UIElement)sepa2).Visibility = (Visibility)2;
			((UIElement)gridTransport).Visibility = (Visibility)2;
			((UIElement)gridTls).Visibility = (Visibility)2;
			break;
		case EConfigType.Anytls:
			((UIElement)gridAnytls).Visibility = (Visibility)0;
			((UIElement)sepa2).Visibility = (Visibility)2;
			((UIElement)gridTransport).Visibility = (Visibility)2;
			((UIElement)cmbCoreType).IsEnabled = false;
			list.Add("reality");
			((UIElement)gridFinalmask).Visibility = (Visibility)2;
			break;
		case EConfigType.Naive:
			((UIElement)gridNaive).Visibility = (Visibility)0;
			((UIElement)sepa2).Visibility = (Visibility)2;
			((UIElement)gridTransport).Visibility = (Visibility)2;
			((UIElement)cmbCoreType).IsEnabled = false;
			((UIElement)gridFinalmask).Visibility = (Visibility)2;
			((UIElement)cmbFingerprint).IsEnabled = false;
			((UIElement)cmbAlpn).IsEnabled = false;
			((UIElement)togAllowInsecure).IsEnabled = false;
			((ItemsControl)cmbCongestionControl12).ItemsSource = Global.NaiveCongestionControls;
			break;
		case EConfigType.MASQUE:
			((UIElement)gridMasque).Visibility = (Visibility)0;
			((UIElement)sepa2).Visibility = (Visibility)2;
			((UIElement)gridTransport).Visibility = (Visibility)2;
			((UIElement)cmbFingerprint).IsEnabled = false;
			((UIElement)cmbAlpn).IsEnabled = false;
			break;
		}
		((ItemsControl)cmbStreamSecurity).ItemsSource = list;
		((Selector)cmbStreamSecurity).SelectedItem = profileItem.StreamSecurity;
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		((UIElement)txtRemarks).Focus();
	}

	private void CmbNetwork_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		SetTransportGridVisibility();
	}

	private void CmbHeaderTypeRaw_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		SetRawHttpFieldsVisibility();
	}

	private void CmbStreamSecurity_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		string text = ((Selector)cmbStreamSecurity).SelectedItem.ToString();
		if (text == "reality")
		{
			((UIElement)gridRealityMore).Visibility = (Visibility)0;
			((UIElement)gridTlsMore).Visibility = (Visibility)2;
		}
		else if (text == "tls")
		{
			((UIElement)gridRealityMore).Visibility = (Visibility)2;
			((UIElement)gridTlsMore).Visibility = (Visibility)0;
		}
		else
		{
			((UIElement)gridRealityMore).Visibility = (Visibility)2;
			((UIElement)gridTlsMore).Visibility = (Visibility)2;
		}
	}

	private void btnGUID_Click(object sender, RoutedEventArgs e)
	{
		TextBox obj = txtId;
		string text = (txtId5.Text = Utils.GetGuid());
		obj.Text = text;
	}

	private void SetTransportGridVisibility()
	{
		string text = ((Selector)cmbNetwork).SelectedItem?.ToString();
		if (text.IsNullOrEmpty())
		{
			text = "raw";
		}
		((UIElement)gridTransportRaw).Visibility = (Visibility)2;
		((UIElement)gridTransportKcp).Visibility = (Visibility)2;
		((UIElement)gridTransportWs).Visibility = (Visibility)2;
		((UIElement)gridTransportHttpupgrade).Visibility = (Visibility)2;
		((UIElement)gridTransportXhttp).Visibility = (Visibility)2;
		((UIElement)gridTransportGrpc).Visibility = (Visibility)2;
		switch (text)
		{
		case "raw":
			((UIElement)gridTransportRaw).Visibility = (Visibility)0;
			break;
		case "kcp":
			((UIElement)gridTransportKcp).Visibility = (Visibility)0;
			break;
		case "ws":
			((UIElement)gridTransportWs).Visibility = (Visibility)0;
			break;
		case "httpupgrade":
			((UIElement)gridTransportHttpupgrade).Visibility = (Visibility)0;
			break;
		case "xhttp":
			((UIElement)gridTransportXhttp).Visibility = (Visibility)0;
			break;
		case "grpc":
			((UIElement)gridTransportGrpc).Visibility = (Visibility)0;
			break;
		default:
			((UIElement)gridTransportRaw).Visibility = (Visibility)0;
			break;
		}
		SetRawHttpFieldsVisibility();
	}

	private void SetRawHttpFieldsVisibility()
	{
		string text = ((Selector)cmbNetwork).SelectedItem?.ToString();
		if (text.IsNullOrEmpty())
		{
			text = "raw";
		}
		string text2 = ((Selector)cmbHeaderTypeRaw).SelectedItem?.ToString();
		bool flag = text == "raw" && text2 == "http";
		((UIElement)gridTransportRawHttp).Visibility = (Visibility)((!flag) ? 2 : 0);
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/addserverwindow.xaml", UriKind.Relative);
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
		//IL_054e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0558: Expected O, but got Unknown
		//IL_055b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0565: Expected O, but got Unknown
		//IL_0568: Unknown result type (might be due to invalid IL or missing references)
		//IL_0572: Expected O, but got Unknown
		//IL_0575: Unknown result type (might be due to invalid IL or missing references)
		//IL_057f: Expected O, but got Unknown
		//IL_0582: Unknown result type (might be due to invalid IL or missing references)
		//IL_058c: Expected O, but got Unknown
		//IL_058f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0599: Expected O, but got Unknown
		//IL_059c: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a6: Expected O, but got Unknown
		//IL_05a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b3: Expected O, but got Unknown
		//IL_05b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c0: Expected O, but got Unknown
		//IL_05c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cd: Expected O, but got Unknown
		//IL_05d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05da: Expected O, but got Unknown
		//IL_05dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e7: Expected O, but got Unknown
		//IL_05ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f4: Expected O, but got Unknown
		//IL_05f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0601: Expected O, but got Unknown
		//IL_0604: Unknown result type (might be due to invalid IL or missing references)
		//IL_060e: Expected O, but got Unknown
		//IL_0611: Unknown result type (might be due to invalid IL or missing references)
		//IL_061b: Expected O, but got Unknown
		//IL_061e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0628: Expected O, but got Unknown
		//IL_062b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0635: Expected O, but got Unknown
		//IL_0638: Unknown result type (might be due to invalid IL or missing references)
		//IL_0642: Expected O, but got Unknown
		//IL_0645: Unknown result type (might be due to invalid IL or missing references)
		//IL_064f: Expected O, but got Unknown
		//IL_0652: Unknown result type (might be due to invalid IL or missing references)
		//IL_065c: Expected O, but got Unknown
		//IL_065f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0669: Expected O, but got Unknown
		//IL_066c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0676: Expected O, but got Unknown
		//IL_0679: Unknown result type (might be due to invalid IL or missing references)
		//IL_0683: Expected O, but got Unknown
		//IL_0686: Unknown result type (might be due to invalid IL or missing references)
		//IL_0690: Expected O, but got Unknown
		//IL_0693: Unknown result type (might be due to invalid IL or missing references)
		//IL_069d: Expected O, but got Unknown
		//IL_06a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_06aa: Expected O, but got Unknown
		//IL_06ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b7: Expected O, but got Unknown
		//IL_06ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c4: Expected O, but got Unknown
		//IL_06c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d1: Expected O, but got Unknown
		//IL_06d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06de: Expected O, but got Unknown
		//IL_06e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06eb: Expected O, but got Unknown
		//IL_06ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f8: Expected O, but got Unknown
		//IL_06fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0705: Expected O, but got Unknown
		//IL_0708: Unknown result type (might be due to invalid IL or missing references)
		//IL_0712: Expected O, but got Unknown
		//IL_0715: Unknown result type (might be due to invalid IL or missing references)
		//IL_071f: Expected O, but got Unknown
		//IL_0722: Unknown result type (might be due to invalid IL or missing references)
		//IL_072c: Expected O, but got Unknown
		//IL_072f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0739: Expected O, but got Unknown
		//IL_073c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0746: Expected O, but got Unknown
		//IL_0749: Unknown result type (might be due to invalid IL or missing references)
		//IL_0753: Expected O, but got Unknown
		//IL_0756: Unknown result type (might be due to invalid IL or missing references)
		//IL_0760: Expected O, but got Unknown
		//IL_0763: Unknown result type (might be due to invalid IL or missing references)
		//IL_076d: Expected O, but got Unknown
		//IL_0770: Unknown result type (might be due to invalid IL or missing references)
		//IL_077a: Expected O, but got Unknown
		//IL_077d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0787: Expected O, but got Unknown
		//IL_078a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0794: Expected O, but got Unknown
		//IL_0797: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a1: Expected O, but got Unknown
		//IL_07a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ae: Expected O, but got Unknown
		//IL_07b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bb: Expected O, but got Unknown
		//IL_07be: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c8: Expected O, but got Unknown
		//IL_07cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d5: Expected O, but got Unknown
		//IL_07d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e2: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			btnSave = (Button)target;
			break;
		case 2:
			btnCancel = (Button)target;
			break;
		case 3:
			cmbCoreType = (ComboBox)target;
			break;
		case 4:
			txtRemarks = (TextBox)target;
			break;
		case 5:
			txtAddress = (TextBox)target;
			break;
		case 6:
			txtPort = (TextBox)target;
			break;
		case 7:
			gridVMess = (Grid)target;
			break;
		case 8:
			txtId = (TextBox)target;
			break;
		case 9:
			btnGUID = (Button)target;
			break;
		case 10:
			txtAlterId = (TextBox)target;
			break;
		case 11:
			cmbSecurity = (ComboBox)target;
			break;
		case 12:
			togmuxEnabled = (ToggleButton)target;
			break;
		case 13:
			gridSs = (Grid)target;
			break;
		case 14:
			txtId3 = (TextBox)target;
			break;
		case 15:
			cmbSecurity3 = (ComboBox)target;
			break;
		case 16:
			togUotEnabled3 = (ToggleButton)target;
			break;
		case 17:
			togmuxEnabled3 = (ToggleButton)target;
			break;
		case 18:
			gridSocks = (Grid)target;
			break;
		case 19:
			txtSecurity4 = (TextBox)target;
			break;
		case 20:
			txtId4 = (TextBox)target;
			break;
		case 21:
			tbHttpHeaders = (TextBlock)target;
			break;
		case 22:
			txtHttpHeadersJson = (TextBox)target;
			break;
		case 23:
			gridVLESS = (Grid)target;
			break;
		case 24:
			txtId5 = (TextBox)target;
			break;
		case 25:
			btnGUID5 = (Button)target;
			break;
		case 26:
			cmbFlow5 = (ComboBox)target;
			break;
		case 27:
			txtSecurity5 = (TextBox)target;
			break;
		case 28:
			togmuxEnabled5 = (ToggleButton)target;
			break;
		case 29:
			gridTrojan = (Grid)target;
			break;
		case 30:
			txtId6 = (TextBox)target;
			break;
		case 31:
			cmbFlow6 = (ComboBox)target;
			break;
		case 32:
			togmuxEnabled6 = (ToggleButton)target;
			break;
		case 33:
			gridHysteria2 = (Grid)target;
			break;
		case 34:
			txtId7 = (TextBox)target;
			break;
		case 35:
			txtPath7 = (TextBox)target;
			break;
		case 36:
			txtMinGeckoPacketSize = (TextBox)target;
			break;
		case 37:
			txtMaxGeckoPacketSize = (TextBox)target;
			break;
		case 38:
			txtHy2RealmUrl = (TextBox)target;
			break;
		case 39:
			txtPorts7 = (TextBox)target;
			break;
		case 40:
			txtHopInt7 = (TextBox)target;
			break;
		case 41:
			txtUpMbps7 = (TextBox)target;
			break;
		case 42:
			txtDownMbps7 = (TextBox)target;
			break;
		case 43:
			gridTuic = (Grid)target;
			break;
		case 44:
			txtId8 = (TextBox)target;
			break;
		case 45:
			txtSecurity8 = (TextBox)target;
			break;
		case 46:
			cmbCongestionControl8 = (ComboBox)target;
			break;
		case 47:
			gridWireguard = (Grid)target;
			break;
		case 48:
			txtId9 = (TextBox)target;
			break;
		case 49:
			txtPublicKey9 = (TextBox)target;
			break;
		case 50:
			txtPreSharedKey9 = (TextBox)target;
			break;
		case 51:
			txtPath9 = (TextBox)target;
			break;
		case 52:
			txtRequestHost9 = (TextBox)target;
			break;
		case 53:
			txtShortId9 = (TextBox)target;
			break;
		case 54:
			txtDns = (TextBox)target;
			break;
		case 55:
			gridAnytls = (Grid)target;
			break;
		case 56:
			txtId11 = (TextBox)target;
			break;
		case 57:
			gridNaive = (Grid)target;
			break;
		case 58:
			txtId12 = (TextBox)target;
			break;
		case 59:
			txtSecurity12 = (TextBox)target;
			break;
		case 60:
			togNaiveQuic12 = (ToggleButton)target;
			break;
		case 61:
			cmbCongestionControl12 = (ComboBox)target;
			break;
		case 62:
			txtInsecureConcurrency12 = (TextBox)target;
			break;
		case 63:
			togUotEnabled12 = (ToggleButton)target;
			break;
		case 64:
			gridMasque = (Grid)target;
			break;
		case 65:
			txtId14 = (TextBox)target;
			break;
		case 66:
			txtSecurity14 = (TextBox)target;
			break;
		case 67:
			txtPath14 = (TextBox)target;
			break;
		case 68:
			txtHeaders14 = (TextBox)target;
			break;
		case 69:
			sepa2 = (Separator)target;
			break;
		case 70:
			gridTransport = (Grid)target;
			break;
		case 71:
			cmbNetwork = (ComboBox)target;
			break;
		case 72:
			gridTransportRaw = (Grid)target;
			break;
		case 73:
			cmbHeaderTypeRaw = (ComboBox)target;
			break;
		case 74:
			gridTransportRawHttp = (Grid)target;
			break;
		case 75:
			txtRequestHostRaw = (TextBox)target;
			break;
		case 76:
			txtPathRaw = (TextBox)target;
			break;
		case 77:
			gridTransportXhttp = (Grid)target;
			break;
		case 78:
			cmbHeaderTypeXhttp = (ComboBox)target;
			break;
		case 79:
			txtRequestHostXhttp = (TextBox)target;
			break;
		case 80:
			txtPathXhttp = (TextBox)target;
			break;
		case 81:
			txtExtraXhttp = (TextBox)target;
			break;
		case 82:
			gridTransportKcp = (Grid)target;
			break;
		case 83:
			cmbHeaderTypeKcp = (ComboBox)target;
			break;
		case 84:
			txtKcpMtu = (TextBox)target;
			break;
		case 85:
			txtKcpSeed = (TextBox)target;
			break;
		case 86:
			gridTransportGrpc = (Grid)target;
			break;
		case 87:
			cmbHeaderTypeGrpc = (ComboBox)target;
			break;
		case 88:
			txtRequestHostGrpc = (TextBox)target;
			break;
		case 89:
			txtPathGrpc = (TextBox)target;
			break;
		case 90:
			gridTransportWs = (Grid)target;
			break;
		case 91:
			txtRequestHostWs = (TextBox)target;
			break;
		case 92:
			txtPathWs = (TextBox)target;
			break;
		case 93:
			gridTransportHttpupgrade = (Grid)target;
			break;
		case 94:
			txtRequestHostHttpupgrade = (TextBox)target;
			break;
		case 95:
			txtPathHttpupgrade = (TextBox)target;
			break;
		case 96:
			gridFinalmask = (Grid)target;
			break;
		case 97:
			txtFinalmask = (TextBox)target;
			break;
		case 98:
			gridTls = (Grid)target;
			break;
		case 99:
			cmbStreamSecurity = (ComboBox)target;
			break;
		case 100:
			gridTlsMore = (Grid)target;
			break;
		case 101:
			txtSNI = (TextBox)target;
			break;
		case 102:
			cmbFingerprint = (ComboBox)target;
			break;
		case 103:
			cmbAlpn = (ComboBox)target;
			break;
		case 104:
			togAllowInsecure = (ToggleButton)target;
			break;
		case 105:
			txtEchConfigList = (TextBox)target;
			break;
		case 106:
			txtVerifyPeerCertByName = (TextBox)target;
			break;
		case 107:
			labCertPinning = (TextBlock)target;
			break;
		case 108:
			btnFetchCert = (Button)target;
			break;
		case 109:
			btnFetchCertChain = (Button)target;
			break;
		case 110:
			txtCertSha256Pinning = (TextBox)target;
			break;
		case 111:
			txtCert = (TextBox)target;
			break;
		case 112:
			gridRealityMore = (Grid)target;
			break;
		case 113:
			txtSNI2 = (TextBox)target;
			break;
		case 114:
			cmbFingerprint2 = (ComboBox)target;
			break;
		case 115:
			txtPublicKey = (TextBox)target;
			break;
		case 116:
			txtShortId = (TextBox)target;
			break;
		case 117:
			txtSpiderX = (TextBox)target;
			break;
		case 118:
			txtMldsa65Verify = (TextBox)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
