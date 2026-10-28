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
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class SubEditWindow : WindowBase<SubEditViewModel>, IComponentConnector
{
	internal Button btnSave;

	internal Button btnCancel;

	internal TextBox txtRemarks;

	internal TextBox txtUrl;

	internal TextBox txtMoreUrl;

	internal ToggleButton togEnable;

	internal TextBox txtAutoUpdateInterval;

	internal TextBox txtFilter;

	internal ComboBox cmbConvertTarget;

	internal TextBox txtUserAgent;

	internal TextBox txtRequestHeaders;

	internal TextBox txtSort;

	internal TextBox txtPrevProfile;

	internal Button btnSelectPrevProfile;

	internal TextBox txtNextProfile;

	internal Button btnSelectNextProfile;

	internal ComboBox cmbCustomCoreType;

	internal TextBox txtPreSocksPort;

	internal TextBox txtMemo;

	private bool _contentLoaded;

	public SubEditWindow()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		InitializeComponent();
		((FrameworkElement)this).Loaded += new RoutedEventHandler(Window_Loaded);
		((ItemsControl)cmbConvertTarget).ItemsSource = Global.SubConvertTargets;
		((ItemsControl)cmbCustomCoreType).ItemsSource = (from t in Utils.GetEnumNames<ECoreType>()
			where t != "v2rayN"
			select t).ToList().AppendEmpty();
		this.WhenActivated<SubEditWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.Remarks, (SubEditWindow v) => v.txtRemarks.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.Url, (SubEditWindow v) => v.txtUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.MoreUrl, (SubEditWindow v) => v.txtMoreUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.Enabled, (SubEditWindow v) => v.togEnable.IsChecked).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.AutoUpdateInterval, (SubEditWindow v) => v.txtAutoUpdateInterval.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.UserAgent, (SubEditWindow v) => v.txtUserAgent.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.RequestHeaders, (SubEditWindow v) => v.txtRequestHeaders.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.Sort, (SubEditWindow v) => v.txtSort.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.Filter, (SubEditWindow v) => v.txtFilter.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.ConvertTarget, (SubEditWindow v) => v.cmbConvertTarget.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.PrevProfile, (SubEditWindow v) => v.txtPrevProfile.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.NextProfile, (SubEditWindow v) => v.txtNextProfile.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.PreSocksPort, (SubEditWindow v) => v.txtPreSocksPort.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.SelectedSource.Memo, (SubEditWindow v) => v.txtMemo.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubEditViewModel vm) => vm.CustomCoreType, (SubEditWindow v) => v.cmbCustomCoreType.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubEditViewModel vm) => vm.SelectPrevProfileCmd, (SubEditWindow v) => v.btnSelectPrevProfile).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubEditViewModel vm) => vm.SelectNextProfileCmd, (SubEditWindow v) => v.btnSelectNextProfile).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubEditViewModel vm) => vm.SaveCmd, (SubEditWindow v) => v.btnSave).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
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
			Uri uri = new Uri("/v2rayN;component/views/subeditwindow.xaml", UriKind.Relative);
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
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected O, but got Unknown
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Expected O, but got Unknown
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected O, but got Unknown
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Expected O, but got Unknown
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Expected O, but got Unknown
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Expected O, but got Unknown
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Expected O, but got Unknown
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Expected O, but got Unknown
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Expected O, but got Unknown
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Expected O, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Expected O, but got Unknown
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Expected O, but got Unknown
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Expected O, but got Unknown
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Expected O, but got Unknown
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Expected O, but got Unknown
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Expected O, but got Unknown
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Expected O, but got Unknown
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Expected O, but got Unknown
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Expected O, but got Unknown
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
			txtUrl = (TextBox)target;
			break;
		case 5:
			txtMoreUrl = (TextBox)target;
			break;
		case 6:
			togEnable = (ToggleButton)target;
			break;
		case 7:
			txtAutoUpdateInterval = (TextBox)target;
			break;
		case 8:
			txtFilter = (TextBox)target;
			break;
		case 9:
			cmbConvertTarget = (ComboBox)target;
			break;
		case 10:
			txtUserAgent = (TextBox)target;
			break;
		case 11:
			txtRequestHeaders = (TextBox)target;
			break;
		case 12:
			txtSort = (TextBox)target;
			break;
		case 13:
			txtPrevProfile = (TextBox)target;
			break;
		case 14:
			btnSelectPrevProfile = (Button)target;
			break;
		case 15:
			txtNextProfile = (TextBox)target;
			break;
		case 16:
			btnSelectNextProfile = (Button)target;
			break;
		case 17:
			cmbCustomCoreType = (ComboBox)target;
			break;
		case 18:
			txtPreSocksPort = (TextBox)target;
			break;
		case 19:
			txtMemo = (TextBox)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
