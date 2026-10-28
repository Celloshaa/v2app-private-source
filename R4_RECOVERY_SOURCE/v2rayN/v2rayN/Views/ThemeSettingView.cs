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
using v2rayN.ViewModels;

namespace v2rayN.Views;

public class ThemeSettingView : ReactiveUserControl<ThemeSettingViewModel>, IComponentConnector
{
	internal ComboBox cmbCurrentTheme;

	internal ComboBox cmbSwatches;

	internal ComboBox cmbCurrentFontSize;

	internal ComboBox cmbCurrentLanguage;

	private bool _contentLoaded;

	public ThemeSettingView()
	{
		InitializeComponent();
		base.ViewModel = new ThemeSettingViewModel();
		((ItemsControl)cmbCurrentTheme).ItemsSource = Utils.GetEnumNames<ETheme>().Take(3).ToList();
		((ItemsControl)cmbCurrentFontSize).ItemsSource = Enumerable.Range(8, 13).ToList();
		((ItemsControl)cmbCurrentLanguage).ItemsSource = Global.LanguageOptions;
		this.WhenActivated<ThemeSettingView>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.Bind(base.ViewModel, (ThemeSettingViewModel vm) => vm.CurrentTheme, (ThemeSettingView v) => ((Selector)v.cmbCurrentTheme).SelectedValue).DisposeWith(disposables);
			this.OneWayBind(base.ViewModel, (ThemeSettingViewModel vm) => vm.Swatches, (ThemeSettingView v) => ((ItemsControl)v.cmbSwatches).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ThemeSettingViewModel vm) => vm.SelectedSwatch, (ThemeSettingView v) => ((Selector)v.cmbSwatches).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ThemeSettingViewModel vm) => vm.CurrentFontSize, (ThemeSettingView v) => v.cmbCurrentFontSize.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (ThemeSettingViewModel vm) => vm.CurrentLanguage, (ThemeSettingView v) => ((Selector)v.cmbCurrentLanguage).SelectedValue).DisposeWith(disposables);
		});
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/themesettingview.xaml", UriKind.Relative);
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
			cmbCurrentTheme = (ComboBox)target;
			break;
		case 2:
			cmbSwatches = (ComboBox)target;
			break;
		case 3:
			cmbCurrentFontSize = (ComboBox)target;
			break;
		case 4:
			cmbCurrentLanguage = (ComboBox)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
