using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.ViewModels;

namespace v2rayN.Views;

public class CheckUpdateView : ReactiveUserControl<CheckUpdateViewModel>, IComponentConnector
{
	internal ToggleButton togEnableUpdateViaProxy;

	internal Button btnCheckOnly;

	internal Button btnCheckUpdate;

	internal ListView lstCheckUpdates;

	private bool _contentLoaded;

	public CheckUpdateView()
	{
		InitializeComponent();
		this.WhenActivated<CheckUpdateView>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (CheckUpdateViewModel vm) => vm.CheckUpdateModels, (CheckUpdateView v) => ((ItemsControl)v.lstCheckUpdates).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (CheckUpdateViewModel vm) => vm.EnableUpdateViaProxy, (CheckUpdateView v) => v.togEnableUpdateViaProxy.IsChecked).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (CheckUpdateViewModel vm) => vm.CheckOnlyCmd, (CheckUpdateView v) => v.btnCheckOnly).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (CheckUpdateViewModel vm) => vm.CheckUpdateCmd, (CheckUpdateView v) => v.btnCheckUpdate).DisposeWith(disposables);
		});
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/checkupdateview.xaml", UriKind.Relative);
			Application.LoadComponent((object)this, uri);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Expected O, but got Unknown
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected O, but got Unknown
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			togEnableUpdateViaProxy = (ToggleButton)target;
			break;
		case 2:
			btnCheckOnly = (Button)target;
			break;
		case 3:
			btnCheckUpdate = (Button)target;
			break;
		case 4:
			lstCheckUpdates = (ListView)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
