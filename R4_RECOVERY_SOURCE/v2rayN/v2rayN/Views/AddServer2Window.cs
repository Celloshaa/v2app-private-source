using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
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
using ServiceLib.Resx;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class AddServer2Window : WindowBase<AddServer2ViewModel>, IComponentConnector
{
	internal Button btnSave;

	internal Button btnCancel;

	internal TextBox txtRemarks;

	internal TextBox txtAddress;

	internal Button btnBrowse;

	internal Button btnEdit;

	internal ComboBox cmbCoreType;

	internal Grid gridCustomServer;

	internal ToggleButton togDisplayLog;

	internal TextBox txtPreSocksPort;

	internal Grid gridCustomOutbound;

	internal ToggleButton togSingBoxEndpoint;

	private bool _contentLoaded;

	public AddServer2Window()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		InitializeComponent();
		((FrameworkElement)this).Loaded += new RoutedEventHandler(Window_Loaded);
		((ItemsControl)cmbCoreType).ItemsSource = (from t in Utils.GetEnumNames<ECoreType>()
			where t != "v2rayN"
			select t).ToList().AppendEmpty();
		this.WhenActivated<AddServer2Window>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.WhenAnyValue((AddServer2Window v) => v.ViewModel.SelectedSource).KeepNotNull().Subscribe(InitializeData)
				.DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServer2ViewModel vm) => vm.SelectedSource.Remarks, (AddServer2Window v) => v.txtRemarks.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServer2ViewModel vm) => vm.SelectedSource.Address, (AddServer2Window v) => v.txtAddress.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServer2ViewModel vm) => vm.CoreType, (AddServer2Window v) => v.cmbCoreType.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServer2ViewModel vm) => vm.SelectedSource.DisplayLog, (AddServer2Window v) => v.togDisplayLog.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServer2ViewModel vm) => vm.SelectedSource.PreSocksPort, (AddServer2Window v) => v.txtPreSocksPort.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddServer2ViewModel vm) => vm.IsSingboxEndpoint, (AddServer2Window v) => v.togSingBoxEndpoint.IsChecked).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddServer2ViewModel vm) => vm.BrowseServerCmd, (AddServer2Window v) => v.btnBrowse).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddServer2ViewModel vm) => vm.EditServerCmd, (AddServer2Window v) => v.btnEdit).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddServer2ViewModel vm) => vm.SaveServerCmd, (AddServer2Window v) => v.btnSave).DisposeWith(disposables);
			base.ViewModel.BrowseConfigFileInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, string?> interaction)
			{
				if (UI.OpenFileDialog(out string fileName, "Config|*.json|YAML|*.yaml;*.yml|All|*.*") != true)
				{
					interaction.SetOutput(null);
				}
				else
				{
					interaction.SetOutput(fileName);
				}
			}).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private void InitializeData(ProfileItem profileItem)
	{
		if (profileItem.ConfigType == EConfigType.Custom)
		{
			((Window)this).Title = ResUI.menuAddCustomServer;
			((ItemsControl)cmbCoreType).ItemsSource = (from t in Utils.GetEnumNames<ECoreType>()
				where t != "v2rayN"
				select t).ToList();
			((UIElement)gridCustomServer).Visibility = (Visibility)0;
			((UIElement)gridCustomOutbound).Visibility = (Visibility)2;
		}
		else if (profileItem.ConfigType == EConfigType.Outbound)
		{
			((Window)this).Title = ResUI.menuAddCustomOutboundServer;
			((ItemsControl)cmbCoreType).ItemsSource = Global.CoreTypes;
			((UIElement)gridCustomServer).Visibility = (Visibility)2;
			((UIElement)gridCustomOutbound).Visibility = (Visibility)0;
		}
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		((UIElement)txtRemarks).Focus();
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/addserver2window.xaml", UriKind.Relative);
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
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Expected O, but got Unknown
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Expected O, but got Unknown
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected O, but got Unknown
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Expected O, but got Unknown
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Expected O, but got Unknown
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Expected O, but got Unknown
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
		switch (connectionId)
		{
		case 1:
			btnSave = (Button)target;
			break;
		case 2:
			btnCancel = (Button)target;
			break;
		case 3:
			txtRemarks = (TextBox)target;
			break;
		case 4:
			txtAddress = (TextBox)target;
			break;
		case 5:
			btnBrowse = (Button)target;
			break;
		case 6:
			btnEdit = (Button)target;
			break;
		case 7:
			cmbCoreType = (ComboBox)target;
			break;
		case 8:
			gridCustomServer = (Grid)target;
			break;
		case 9:
			togDisplayLog = (ToggleButton)target;
			break;
		case 10:
			txtPreSocksPort = (TextBox)target;
			break;
		case 11:
			gridCustomOutbound = (Grid)target;
			break;
		case 12:
			togSingBoxEndpoint = (ToggleButton)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
