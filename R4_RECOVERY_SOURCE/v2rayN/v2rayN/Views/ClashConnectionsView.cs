using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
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
using ServiceLib.Common;
using ServiceLib.Events;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.ViewModels;
using v2rayN.Base;

namespace v2rayN.Views;

public class ClashConnectionsView : ReactiveUserControl<ClashConnectionsViewModel>, IComponentConnector
{
	private static Config _config;

	private static readonly string _tag = "ClashConnectionsView";

	internal TextBox txtHostFilter;

	internal Button btnConnectionCloseAll;

	internal Button btnAutofitColumnWidth;

	internal ToggleButton togAutoRefresh;

	internal DataGrid lstConnections;

	internal MenuItem menuConnectionClose;

	internal MenuItem menuConnectionCloseAll;

	private bool _contentLoaded;

	public ClashConnectionsView()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected O, but got Unknown
		InitializeComponent();
		_config = AppManager.Instance.Config;
		((ButtonBase)btnAutofitColumnWidth).Click += new RoutedEventHandler(BtnAutofitColumnWidth_Click);
		this.WhenActivated<ClashConnectionsView>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (ClashConnectionsViewModel vm) => vm.ConnectionItems, (ClashConnectionsView v) => ((ItemsControl)v.lstConnections).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ClashConnectionsViewModel vm) => vm.SelectedSource, (ClashConnectionsView v) => ((Selector)v.lstConnections).SelectedItem).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ClashConnectionsViewModel vm) => vm.ConnectionCloseCmd, (ClashConnectionsView v) => v.menuConnectionClose).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ClashConnectionsViewModel vm) => vm.ConnectionCloseAllCmd, (ClashConnectionsView v) => v.menuConnectionCloseAll).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ClashConnectionsViewModel vm) => vm.HostFilter, (ClashConnectionsView v) => v.txtHostFilter.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (ClashConnectionsViewModel vm) => vm.ConnectionCloseAllCmd, (ClashConnectionsView v) => v.btnConnectionCloseAll).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ClashConnectionsViewModel vm) => vm.AutoRefresh, (ClashConnectionsView v) => v.togAutoRefresh.IsChecked).DisposeWith(disposables);
			AppEvents.AppExitRequested.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(delegate
			{
				StorageUI();
			})
				.DisposeWith(disposables);
		});
		RestoreUI();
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
			foreach (DataGridColumn column in lstConnections.Columns)
			{
				column.Width = new DataGridLength(1.0, (DataGridLengthUnitType)0);
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void btnClose_Click(object sender, RoutedEventArgs e)
	{
		base.ViewModel?.ClashConnectionClose(all: false);
	}

	private void RestoreUI()
	{
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			List<ColumnItem> list = _config.ClashUIItem?.ConnectionsColumnItem?.OrderBy((ColumnItem t) => t.Index).ToList();
			if (list == null)
			{
				return;
			}
			int num = 0;
			foreach (ColumnItem item in list)
			{
				foreach (MyDGTextColumn item2 in lstConnections.Columns.Cast<MyDGTextColumn>())
				{
					if (item2.ExName == item.Name)
					{
						if (item.Width > 0)
						{
							((DataGridColumn)item2).Width = DataGridLength.op_Implicit((double)item.Width);
						}
						((DataGridColumn)item2).DisplayIndex = checked(num++);
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void StorageUI()
	{
		try
		{
			List<ColumnItem> list = new List<ColumnItem>();
			foreach (MyDGTextColumn item in lstConnections.Columns.Cast<MyDGTextColumn>())
			{
				string exName = item.ExName;
				if (!string.IsNullOrWhiteSpace(exName))
				{
					list.Add(new ColumnItem
					{
						Name = exName,
						Width = checked((int)((DataGridColumn)item).ActualWidth),
						Index = ((DataGridColumn)item).DisplayIndex
					});
				}
			}
			_config.ClashUIItem.ConnectionsColumnItem = list;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/clashconnectionsview.xaml", UriKind.Relative);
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
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected O, but got Unknown
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Expected O, but got Unknown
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
		switch (connectionId)
		{
		case 1:
			txtHostFilter = (TextBox)target;
			break;
		case 2:
			btnConnectionCloseAll = (Button)target;
			break;
		case 3:
			btnAutofitColumnWidth = (Button)target;
			break;
		case 4:
			togAutoRefresh = (ToggleButton)target;
			break;
		case 5:
			lstConnections = (DataGrid)target;
			break;
		case 6:
			menuConnectionClose = (MenuItem)target;
			break;
		case 7:
			menuConnectionCloseAll = (MenuItem)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
