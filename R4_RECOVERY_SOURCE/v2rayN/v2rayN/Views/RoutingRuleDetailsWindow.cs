using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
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
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class RoutingRuleDetailsWindow : WindowBase<RoutingRuleDetailsViewModel>, IComponentConnector
{
	internal TextBox txtRemarks;

	internal ToggleButton togEnabled;

	internal ComboBox cmbRuleType;

	internal ComboBox cmbOutboundTag;

	internal Button btnSelectProfile;

	internal TextBox txtPort;

	internal ListBox clbProtocol;

	internal ListBox clbInboundTag;

	internal ComboBox cmbNetwork;

	internal CheckBox chkAutoSort;

	internal Button btnSave;

	internal Button btnCancel;

	internal TextBox txtDomain;

	internal TextBox txtIP;

	internal TextBox txtProcess;

	private bool _contentLoaded;

	public RoutingRuleDetailsWindow()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected O, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected O, but got Unknown
		InitializeComponent();
		((FrameworkElement)this).Loaded += new RoutedEventHandler(Window_Loaded);
		((Selector)clbProtocol).SelectionChanged += new SelectionChangedEventHandler(ClbProtocol_SelectionChanged);
		((Selector)clbInboundTag).SelectionChanged += new SelectionChangedEventHandler(ClbInboundTag_SelectionChanged);
		((ItemsControl)cmbOutboundTag).ItemsSource = Global.OutboundTags;
		((ItemsControl)clbProtocol).ItemsSource = Global.RuleProtocols;
		((ItemsControl)clbInboundTag).ItemsSource = Global.InboundTags;
		((ItemsControl)cmbNetwork).ItemsSource = Global.RuleNetworks;
		((ItemsControl)cmbRuleType).ItemsSource = Utils.GetEnumNames<ERuleType>().AppendEmpty();
		this.WhenActivated<RoutingRuleDetailsWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.WhenAnyValue((RoutingRuleDetailsWindow v) => v.ViewModel.SelectedSource).KeepNotNull().Subscribe(InitializeData)
				.DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.Remarks, (RoutingRuleDetailsWindow v) => v.txtRemarks.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.OutboundTag, (RoutingRuleDetailsWindow v) => v.cmbOutboundTag.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.Port, (RoutingRuleDetailsWindow v) => v.txtPort.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.Network, (RoutingRuleDetailsWindow v) => v.cmbNetwork.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.Enabled, (RoutingRuleDetailsWindow v) => v.togEnabled.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.Domain, (RoutingRuleDetailsWindow v) => v.txtDomain.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.IP, (RoutingRuleDetailsWindow v) => v.txtIP.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.Process, (RoutingRuleDetailsWindow v) => v.txtProcess.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.AutoSort, (RoutingRuleDetailsWindow v) => ((ToggleButton)v.chkAutoSort).IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.RuleType, (RoutingRuleDetailsWindow v) => v.cmbRuleType.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.SelectProfileCmd, (RoutingRuleDetailsWindow v) => v.btnSelectProfile).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleDetailsViewModel vm) => vm.SaveCmd, (RoutingRuleDetailsWindow v) => v.btnSave).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private void InitializeData(RulesItem rulesItem)
	{
		if (!rulesItem.Id.IsNullOrEmpty())
		{
			rulesItem.Protocol?.ForEach(delegate(string it)
			{
				clbProtocol.SelectedItems.Add(it);
			});
			rulesItem.InboundTag?.ForEach(delegate(string it)
			{
				clbInboundTag.SelectedItems.Add(it);
			});
		}
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		((UIElement)txtRemarks).Focus();
	}

	private void ClbProtocol_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.ProtocolItems = clbProtocol.SelectedItems.Cast<string>().ToList();
		}
	}

	private void ClbInboundTag_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.InboundTagItems = clbInboundTag.SelectedItems.Cast<string>().ToList();
		}
	}

	private void linkRuleobjectDoc_Click(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart("https://xtls.github.io/config/routing.html#ruleobject");
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/routingruledetailswindow.xaml", UriKind.Relative);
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
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Expected O, but got Unknown
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Expected O, but got Unknown
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Expected O, but got Unknown
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Expected O, but got Unknown
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Expected O, but got Unknown
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Expected O, but got Unknown
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Expected O, but got Unknown
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Expected O, but got Unknown
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			txtRemarks = (TextBox)target;
			break;
		case 2:
			togEnabled = (ToggleButton)target;
			break;
		case 3:
			cmbRuleType = (ComboBox)target;
			break;
		case 4:
			cmbOutboundTag = (ComboBox)target;
			break;
		case 5:
			btnSelectProfile = (Button)target;
			break;
		case 6:
			txtPort = (TextBox)target;
			break;
		case 7:
			clbProtocol = (ListBox)target;
			break;
		case 8:
			((Hyperlink)target).Click += new RoutedEventHandler(linkRuleobjectDoc_Click);
			break;
		case 9:
			clbInboundTag = (ListBox)target;
			break;
		case 10:
			cmbNetwork = (ComboBox)target;
			break;
		case 11:
			chkAutoSort = (CheckBox)target;
			break;
		case 12:
			btnSave = (Button)target;
			break;
		case 13:
			btnCancel = (Button)target;
			break;
		case 14:
			txtDomain = (TextBox)target;
			break;
		case 15:
			txtIP = (TextBox)target;
			break;
		case 16:
			txtProcess = (TextBox)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
