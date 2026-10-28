using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.Common;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class SubSettingWindow : WindowBase<SubSettingViewModel>, IComponentConnector
{
	internal Button menuSubAdd;

	internal Button menuSubDelete;

	internal Button menuSubEdit;

	internal Button menuSubShare;

	internal Button menuClose;

	internal DataGrid lstSubscription;

	internal MenuItem menuSubAdd2;

	internal MenuItem menuSubDelete2;

	internal MenuItem menuSubEdit2;

	internal MenuItem menuSubShare2;

	private bool _contentLoaded;

	public SubSettingWindow()
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected O, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected O, but got Unknown
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected O, but got Unknown
		InitializeComponent();
		((Window)this).Closing += SubSettingWindow_Closing;
		((Control)lstSubscription).MouseDoubleClick += new MouseButtonEventHandler(LstSubscription_MouseDoubleClick);
		((Selector)lstSubscription).SelectionChanged += new SelectionChangedEventHandler(LstSubscription_SelectionChanged);
		((ButtonBase)menuClose).Click += new RoutedEventHandler(menuClose_Click);
		this.WhenActivated<SubSettingWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (SubSettingViewModel vm) => vm.SubItems, (SubSettingWindow v) => ((ItemsControl)v.lstSubscription).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (SubSettingViewModel vm) => vm.SelectedSource, (SubSettingWindow v) => ((Selector)v.lstSubscription).SelectedItem).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubSettingViewModel vm) => vm.SubAddCmd, (SubSettingWindow v) => v.menuSubAdd).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubSettingViewModel vm) => vm.SubDeleteCmd, (SubSettingWindow v) => v.menuSubDelete).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubSettingViewModel vm) => vm.SubEditCmd, (SubSettingWindow v) => v.menuSubEdit).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubSettingViewModel vm) => vm.SubShareCmd, (SubSettingWindow v) => v.menuSubShare).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubSettingViewModel vm) => vm.SubAddCmd, (SubSettingWindow v) => v.menuSubAdd2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubSettingViewModel vm) => vm.SubDeleteCmd, (SubSettingWindow v) => v.menuSubDelete2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubSettingViewModel vm) => vm.SubEditCmd, (SubSettingWindow v) => v.menuSubEdit2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (SubSettingViewModel vm) => vm.SubShareCmd, (SubSettingWindow v) => v.menuSubShare2).DisposeWith(disposables);
			base.ViewModel.ShowYesNoInteraction.RegisterHandler(delegate(IInteractionContext<string, bool> interaction)
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Invalid comparison between Unknown and I4
				bool output = (int)UI.ShowYesNo(interaction.Input) != 7;
				interaction.SetOutput(output);
			}).DisposeWith(disposables);
			base.ViewModel.ShareSubInteraction.RegisterHandler(async delegate(IInteractionContext<string, RxVoid> interaction)
			{
				string input = interaction.Input;
				if (input.IsNullOrEmpty())
				{
					interaction.SetOutput(RxVoid.Default);
				}
				else
				{
					await ShareSub(input);
					interaction.SetOutput(RxVoid.Default);
				}
			}).DisposeWith(disposables);
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
	}

	private async Task ShareSub(string url)
	{
		if (!url.IsNullOrEmpty())
		{
			ImageSource qRCode = QRCodeWindowsUtils.GetQRCode(url);
			QrcodeView qrcodeView = new QrcodeView();
			qrcodeView.imgQrcode.Source = qRCode;
			qrcodeView.txtContent.Text = url;
			await DialogHost.Show(qrcodeView, "SubDialog");
		}
	}

	private void SubSettingWindow_Closing(object? sender, CancelEventArgs e)
	{
		SubSettingViewModel? viewModel = base.ViewModel;
		if (viewModel != null && viewModel.IsModified)
		{
			((Window)this).DialogResult = true;
		}
	}

	private void LstSubscription_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		base.ViewModel?.EditSubAsync(blNew: false);
	}

	private void LstSubscription_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.SelectedSources = ((MultiSelector)lstSubscription).SelectedItems.Cast<SubItem>().ToList();
		}
	}

	private void menuClose_Click(object sender, RoutedEventArgs e)
	{
		SubSettingViewModel? viewModel = base.ViewModel;
		if (viewModel != null && viewModel.IsModified)
		{
			((Window)this).DialogResult = true;
		}
		else
		{
			((Window)this).Close();
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/subsettingwindow.xaml", UriKind.Relative);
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
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected O, but got Unknown
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected O, but got Unknown
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Expected O, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Expected O, but got Unknown
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Expected O, but got Unknown
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Expected O, but got Unknown
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Expected O, but got Unknown
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Expected O, but got Unknown
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			menuSubAdd = (Button)target;
			break;
		case 2:
			menuSubDelete = (Button)target;
			break;
		case 3:
			menuSubEdit = (Button)target;
			break;
		case 4:
			menuSubShare = (Button)target;
			break;
		case 5:
			menuClose = (Button)target;
			break;
		case 6:
			lstSubscription = (DataGrid)target;
			break;
		case 7:
			menuSubAdd2 = (MenuItem)target;
			break;
		case 8:
			menuSubDelete2 = (MenuItem)target;
			break;
		case 9:
			menuSubEdit2 = (MenuItem)target;
			break;
		case 10:
			menuSubShare2 = (MenuItem)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
