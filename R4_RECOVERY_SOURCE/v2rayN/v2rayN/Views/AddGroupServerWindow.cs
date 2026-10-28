using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class AddGroupServerWindow : WindowBase<AddGroupServerViewModel>, IComponentConnector
{
	internal Button btnSave;

	internal Button btnCancel;

	internal TextBox txtRemarks;

	internal ComboBox cmbCoreType;

	internal Grid gridPolicyGroup;

	internal ComboBox cmbPolicyGroupType;

	internal TabControl tabControl;

	internal ComboBox cmbSubChildItems;

	internal ComboBox cmbFilter;

	internal DataGrid lstChild;

	internal MenuItem menuAddChildServer;

	internal MenuItem menuRemoveChildServer;

	internal MenuItem menuSelectAllChild;

	internal MenuItem menuMoveTop;

	internal MenuItem menuMoveUp;

	internal MenuItem menuMoveDown;

	internal MenuItem menuMoveBottom;

	internal DataGrid lstPreviewChild;

	private bool _contentLoaded;

	public AddGroupServerWindow()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected O, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Expected O, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected O, but got Unknown
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		InitializeComponent();
		((FrameworkElement)this).Loaded += new RoutedEventHandler(Window_Loaded);
		((UIElement)this).PreviewKeyDown += new KeyEventHandler(AddGroupServerWindow_PreviewKeyDown);
		((Selector)lstChild).SelectionChanged += new SelectionChangedEventHandler(LstChild_SelectionChanged);
		menuSelectAllChild.Click += new RoutedEventHandler(MenuSelectAllChild_Click);
		((Selector)tabControl).SelectionChanged += new SelectionChangedEventHandler(TabControl_SelectionChanged);
		((ItemsControl)cmbCoreType).ItemsSource = Global.CoreTypes;
		((ItemsControl)cmbPolicyGroupType).ItemsSource = new List<string>
		{
			ResUI.TbLeastPing,
			ResUI.TbFallback,
			ResUI.TbRandom,
			ResUI.TbRoundRobin,
			ResUI.TbLeastLoad
		};
		((ItemsControl)cmbFilter).ItemsSource = Global.PolicyGroupDefaultFilterList;
		this.WhenActivated<AddGroupServerWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.WhenAnyValue((AddGroupServerWindow v) => v.ViewModel.SelectedSource).KeepNotNull().Subscribe(InitializeData)
				.DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddGroupServerViewModel vm) => vm.SelectedSource.Remarks, (AddGroupServerWindow v) => v.txtRemarks.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddGroupServerViewModel vm) => vm.CoreType, (AddGroupServerWindow v) => v.cmbCoreType.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddGroupServerViewModel vm) => vm.PolicyGroupType, (AddGroupServerWindow v) => v.cmbPolicyGroupType.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (AddGroupServerViewModel vm) => vm.SubItems, (AddGroupServerWindow v) => ((ItemsControl)v.cmbSubChildItems).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddGroupServerViewModel vm) => vm.SelectedSubItem, (AddGroupServerWindow v) => ((Selector)v.cmbSubChildItems).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddGroupServerViewModel vm) => vm.Filter, (AddGroupServerWindow v) => v.cmbFilter.Text).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (AddGroupServerViewModel vm) => vm.ChildItemsObs, (AddGroupServerWindow v) => ((ItemsControl)v.lstChild).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (AddGroupServerViewModel vm) => vm.SelectedChild, (AddGroupServerWindow v) => ((Selector)v.lstChild).SelectedItem).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (AddGroupServerViewModel vm) => vm.AllProfilePreviewItemsObs, (AddGroupServerWindow v) => ((ItemsControl)v.lstPreviewChild).ItemsSource).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddGroupServerViewModel vm) => vm.AddCmd, (AddGroupServerWindow v) => v.menuAddChildServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddGroupServerViewModel vm) => vm.RemoveCmd, (AddGroupServerWindow v) => v.menuRemoveChildServer).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddGroupServerViewModel vm) => vm.MoveTopCmd, (AddGroupServerWindow v) => v.menuMoveTop).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddGroupServerViewModel vm) => vm.MoveUpCmd, (AddGroupServerWindow v) => v.menuMoveUp).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddGroupServerViewModel vm) => vm.MoveDownCmd, (AddGroupServerWindow v) => v.menuMoveDown).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddGroupServerViewModel vm) => vm.MoveBottomCmd, (AddGroupServerWindow v) => v.menuMoveBottom).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (AddGroupServerViewModel vm) => vm.SaveCmd, (AddGroupServerWindow v) => v.btnSave).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private void InitializeData(ProfileItem profileItem)
	{
		switch (profileItem.ConfigType)
		{
		case EConfigType.PolicyGroup:
			((Window)this).Title = ResUI.TbConfigTypePolicyGroup;
			break;
		case EConfigType.ProxyChain:
			((Window)this).Title = ResUI.TbConfigTypeProxyChain;
			((UIElement)gridPolicyGroup).Visibility = (Visibility)2;
			if (((CollectionView)((ItemsControl)tabControl).Items).Count > 0)
			{
				((ItemsControl)tabControl).Items.RemoveAt(0);
			}
			break;
		}
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		((UIElement)txtRemarks).Focus();
	}

	private void AddGroupServerWindow_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Invalid comparison between Unknown and I4
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Invalid comparison between Unknown and I4
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Invalid comparison between Unknown and I4
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Invalid comparison between Unknown and I4
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Invalid comparison between Unknown and I4
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Invalid comparison between Unknown and I4
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Invalid comparison between Unknown and I4
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Invalid comparison between Unknown and I4
		if (!((UIElement)lstChild).IsKeyboardFocusWithin)
		{
			return;
		}
		if (Keyboard.IsKeyDown((Key)118) || Keyboard.IsKeyDown((Key)119))
		{
			if ((int)e.Key == 44)
			{
				((MultiSelector)lstChild).SelectAll();
			}
			return;
		}
		Key key = e.Key;
		if ((int)key <= 45)
		{
			if ((int)key != 2 && (int)key != 32)
			{
				if ((int)key == 45)
				{
					base.ViewModel?.MoveServer(EMove.Bottom);
				}
			}
			else
			{
				base.ViewModel?.ChildRemoveAsync();
			}
		}
		else if ((int)key != 47)
		{
			if ((int)key != 63)
			{
				if ((int)key == 64)
				{
					base.ViewModel?.MoveServer(EMove.Up);
				}
			}
			else
			{
				base.ViewModel?.MoveServer(EMove.Top);
			}
		}
		else
		{
			base.ViewModel?.MoveServer(EMove.Down);
		}
	}

	private void LstChild_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.SelectedChildren = ((MultiSelector)lstChild).SelectedItems.Cast<ProfileItem>().ToList();
		}
	}

	private void MenuSelectAllChild_Click(object sender, RoutedEventArgs e)
	{
		((MultiSelector)lstChild).SelectAll();
	}

	private async void TabControl_SelectionChanged(object? sender, SelectionChangedEventArgs e)
	{
		try
		{
			object source = ((RoutedEventArgs)e).Source;
			TabControl val = (TabControl)((source is TabControl) ? source : null);
			if (val != null && ((Selector)val).SelectedIndex == checked(((CollectionView)((ItemsControl)val).Items).Count - 1) && ((CollectionView)((ItemsControl)val).Items).Count > 0 && base.ViewModel != null)
			{
				await base.ViewModel.UpdatePreviewList();
			}
		}
		catch
		{
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/addgroupserverwindow.xaml", UriKind.Relative);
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
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Expected O, but got Unknown
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Expected O, but got Unknown
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected O, but got Unknown
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected O, but got Unknown
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Expected O, but got Unknown
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Expected O, but got Unknown
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Expected O, but got Unknown
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Expected O, but got Unknown
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Expected O, but got Unknown
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Expected O, but got Unknown
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Expected O, but got Unknown
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Expected O, but got Unknown
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Expected O, but got Unknown
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Expected O, but got Unknown
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Expected O, but got Unknown
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Expected O, but got Unknown
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Expected O, but got Unknown
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Expected O, but got Unknown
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
			cmbCoreType = (ComboBox)target;
			break;
		case 5:
			gridPolicyGroup = (Grid)target;
			break;
		case 6:
			cmbPolicyGroupType = (ComboBox)target;
			break;
		case 7:
			tabControl = (TabControl)target;
			break;
		case 8:
			cmbSubChildItems = (ComboBox)target;
			break;
		case 9:
			cmbFilter = (ComboBox)target;
			break;
		case 10:
			lstChild = (DataGrid)target;
			break;
		case 11:
			menuAddChildServer = (MenuItem)target;
			break;
		case 12:
			menuRemoveChildServer = (MenuItem)target;
			break;
		case 13:
			menuSelectAllChild = (MenuItem)target;
			break;
		case 14:
			menuMoveTop = (MenuItem)target;
			break;
		case 15:
			menuMoveUp = (MenuItem)target;
			break;
		case 16:
			menuMoveDown = (MenuItem)target;
			break;
		case 17:
			menuMoveBottom = (MenuItem)target;
			break;
		case 18:
			lstPreviewChild = (DataGrid)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
