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
using ServiceLib.Common;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class FullConfigTemplateWindow : WindowBase<FullConfigTemplateViewModel>, IComponentConnector
{
	private static Config _config;

	internal Button btnSave;

	internal Button btnCancel;

	internal ToggleButton rayFullConfigTemplateEnable;

	internal ToggleButton togAddProxyProtocolOutboundOnly4Ray;

	internal TextBox txtProxyDetour4Ray;

	internal TextBox rayFullConfigTemplate;

	internal TextBox rayFullTunConfigTemplate;

	internal ToggleButton sbFullConfigTemplateEnable;

	internal ToggleButton togAddProxyProtocolOutboundOnly4Singbox;

	internal TextBox txtProxyDetour4Singbox;

	internal TextBox sbFullConfigTemplate;

	internal TextBox sbFullTunConfigTemplate;

	private bool _contentLoaded;

	public FullConfigTemplateWindow()
	{
		InitializeComponent();
		_config = AppManager.Instance.Config;
		this.WhenActivated<FullConfigTemplateWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.EnableFullConfigTemplate4Ray, (FullConfigTemplateWindow v) => v.rayFullConfigTemplateEnable.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.FullConfigTemplate4Ray, (FullConfigTemplateWindow v) => v.rayFullConfigTemplate.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.FullTunConfigTemplate4Ray, (FullConfigTemplateWindow v) => v.rayFullTunConfigTemplate.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.AddProxyOnly4Ray, (FullConfigTemplateWindow v) => v.togAddProxyProtocolOutboundOnly4Ray.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.ProxyDetour4Ray, (FullConfigTemplateWindow v) => v.txtProxyDetour4Ray.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.EnableFullConfigTemplate4Singbox, (FullConfigTemplateWindow v) => v.sbFullConfigTemplateEnable.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.FullConfigTemplate4Singbox, (FullConfigTemplateWindow v) => v.sbFullConfigTemplate.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.FullTunConfigTemplate4Singbox, (FullConfigTemplateWindow v) => v.sbFullTunConfigTemplate.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.AddProxyOnly4Singbox, (FullConfigTemplateWindow v) => v.togAddProxyProtocolOutboundOnly4Singbox.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.ProxyDetour4Singbox, (FullConfigTemplateWindow v) => v.txtProxyDetour4Singbox.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (FullConfigTemplateViewModel vm) => vm.SaveCmd, (FullConfigTemplateWindow v) => v.btnSave).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private void linkFullConfigTemplateDoc_Click(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart("https://github.com/2dust/v2rayN/wiki/Description-of-some-ui#%E5%AE%8C%E6%95%B4%E9%85%8D%E7%BD%AE%E6%A8%A1%E6%9D%BF%E8%AE%BE%E7%BD%AE");
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/fullconfigtemplatewindow.xaml", UriKind.Relative);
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
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Expected O, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected O, but got Unknown
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Expected O, but got Unknown
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Expected O, but got Unknown
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Expected O, but got Unknown
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Expected O, but got Unknown
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Expected O, but got Unknown
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Expected O, but got Unknown
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Expected O, but got Unknown
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Expected O, but got Unknown
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Expected O, but got Unknown
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Expected O, but got Unknown
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Expected O, but got Unknown
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			btnSave = (Button)target;
			break;
		case 2:
			btnCancel = (Button)target;
			break;
		case 3:
			((Hyperlink)target).Click += new RoutedEventHandler(linkFullConfigTemplateDoc_Click);
			break;
		case 4:
			rayFullConfigTemplateEnable = (ToggleButton)target;
			break;
		case 5:
			togAddProxyProtocolOutboundOnly4Ray = (ToggleButton)target;
			break;
		case 6:
			txtProxyDetour4Ray = (TextBox)target;
			break;
		case 7:
			rayFullConfigTemplate = (TextBox)target;
			break;
		case 8:
			rayFullTunConfigTemplate = (TextBox)target;
			break;
		case 9:
			((Hyperlink)target).Click += new RoutedEventHandler(linkFullConfigTemplateDoc_Click);
			break;
		case 10:
			sbFullConfigTemplateEnable = (ToggleButton)target;
			break;
		case 11:
			togAddProxyProtocolOutboundOnly4Singbox = (ToggleButton)target;
			break;
		case 12:
			txtProxyDetour4Singbox = (TextBox)target;
			break;
		case 13:
			sbFullConfigTemplate = (TextBox)target;
			break;
		case 14:
			sbFullTunConfigTemplate = (TextBox)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
