using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class ProfilesSelectWindow : WindowBase<ProfilesSelectViewModel>, IComponentConnector, IStyleConnector
{
	internal Button btnSave;

	internal Button btnCancel;

	internal ListBox lstGroup;

	internal Button btnAutofitColumnWidth;

	internal TextBox txtServerFilter;

	internal DataGrid lstProfiles;

	private bool _contentLoaded;

	public ProfilesSelectWindow()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected O, but got Unknown
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Expected O, but got Unknown
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Expected O, but got Unknown
		InitializeComponent();
		ListBox obj = lstGroup;
		Rect workArea = SystemParameters.WorkArea;
		((FrameworkElement)obj).MaxHeight = Math.Floor(((Rect)(ref workArea)).Height * 0.2 / 40.0) * 40.0;
		((ButtonBase)btnAutofitColumnWidth).Click += new RoutedEventHandler(BtnAutofitColumnWidth_Click);
		((UIElement)txtServerFilter).PreviewKeyDown += new KeyEventHandler(TxtServerFilter_PreviewKeyDown);
		((UIElement)lstProfiles).PreviewKeyDown += new KeyEventHandler(LstProfiles_PreviewKeyDown);
		((Selector)lstProfiles).SelectionChanged += new SelectionChangedEventHandler(LstProfiles_SelectionChanged);
		lstProfiles.LoadingRow += LstProfiles_LoadingRow;
		this.WhenActivated<ProfilesSelectWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (ProfilesSelectViewModel vm) => vm.ProfileItems, (ProfilesSelectWindow v) => ((ItemsControl)v.lstProfiles).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ProfilesSelectViewModel vm) => vm.SelectedProfile, (ProfilesSelectWindow v) => ((Selector)v.lstProfiles).SelectedItem).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ProfilesSelectViewModel vm) => vm.SubItems, (ProfilesSelectWindow v) => ((ItemsControl)v.lstGroup).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ProfilesSelectViewModel vm) => vm.SelectedSub, (ProfilesSelectWindow v) => ((Selector)v.lstGroup).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ProfilesSelectViewModel vm) => vm.ServerFilter, (ProfilesSelectWindow v) => v.txtServerFilter.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ProfilesSelectViewModel vm) => vm.SaveCmd, (ProfilesSelectWindow v) => v.btnSave).DisposeWith(disposables);
			this.WhenAnyValue((ProfilesSelectWindow x) => x.ViewModel.MultiSelect).Subscribe(AllowMultiSelect).DisposeWith(disposables);
			base.ViewModel.ProfilesFocusInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, RxVoid> interaction)
			{
				((UIElement)lstProfiles).Focus();
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private void AllowMultiSelect(bool allow)
	{
		if (allow)
		{
			lstProfiles.SelectionMode = (DataGridSelectionMode)1;
			((MultiSelector)lstProfiles).SelectedItems.Clear();
		}
		else
		{
			lstProfiles.SelectionMode = (DataGridSelectionMode)0;
		}
	}

	public void SetConfigTypeFilter(IEnumerable<EConfigType> types, bool exclude = false)
	{
		base.ViewModel?.SetConfigTypeFilter(types, exclude);
	}

	private void LstProfiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.SelectedProfiles = ((MultiSelector)lstProfiles).SelectedItems.Cast<ProfileItemModel>().ToList();
		}
	}

	private void LstProfiles_LoadingRow(object? sender, DataGridRowEventArgs e)
	{
		e.Row.Header = $" {checked(e.Row.GetIndex() + 1)}";
	}

	private void LstProfiles_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		base.ViewModel?.SelectFinish();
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
		ProfilesSelectViewModel? viewModel = base.ViewModel;
		if (viewModel != null && viewModel.MultiSelect)
		{
			((MultiSelector)lstProfiles).SelectAll();
		}
	}

	private void LstProfiles_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Invalid comparison between Unknown and I4
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Invalid comparison between Unknown and I4
		if (Keyboard.IsKeyDown((Key)118) || Keyboard.IsKeyDown((Key)119))
		{
			if ((int)e.Key == 44)
			{
				menuSelectAll_Click(null, null);
				((RoutedEventArgs)e).Handled = true;
			}
		}
		else if ((int)e.Key == 6)
		{
			base.ViewModel?.SelectFinish();
			((RoutedEventArgs)e).Handled = true;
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
			Logging.SaveLog("ProfilesView", ex);
		}
	}

	private void TxtServerFilter_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Invalid comparison between Unknown and I4
		if ((int)e.Key == 6)
		{
			base.ViewModel?.RefreshServers();
			((RoutedEventArgs)e).Handled = true;
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/profilesselectwindow.xaml", UriKind.Relative);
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
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected O, but got Unknown
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected O, but got Unknown
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Expected O, but got Unknown
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Expected O, but got Unknown
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Expected O, but got Unknown
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			btnSave = (Button)target;
			break;
		case 2:
			btnCancel = (Button)target;
			break;
		case 3:
			lstGroup = (ListBox)target;
			break;
		case 4:
			btnAutofitColumnWidth = (Button)target;
			break;
		case 5:
			txtServerFilter = (TextBox)target;
			break;
		case 6:
			lstProfiles = (DataGrid)target;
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
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Expected O, but got Unknown
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Expected O, but got Unknown
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Expected O, but got Unknown
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Expected O, but got Unknown
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		switch (connectionId)
		{
		case 7:
		{
			EventSetter val = new EventSetter();
			val.Event = Control.MouseDoubleClickEvent;
			val.Handler = (Delegate)new MouseButtonEventHandler(LstProfiles_MouseDoubleClick);
			((Collection<SetterBase>)(object)((Style)target).Setters).Add((SetterBase)(object)val);
			break;
		}
		case 8:
		{
			EventSetter val = new EventSetter();
			val.Event = ButtonBase.ClickEvent;
			val.Handler = (Delegate)new RoutedEventHandler(LstProfiles_ColumnHeader_Click);
			((Collection<SetterBase>)(object)((Style)target).Setters).Add((SetterBase)(object)val);
			break;
		}
		}
	}
}
