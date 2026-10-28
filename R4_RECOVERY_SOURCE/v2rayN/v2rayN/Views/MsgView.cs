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
using ServiceLib;
using ServiceLib.Common;
using ServiceLib.ViewModels;
using v2rayN.Common;

namespace v2rayN.Views;

public class MsgView : ReactiveUserControl<MsgViewModel>, IComponentConnector
{
	internal ComboBox cmbMsgFilter;

	internal Button btnCopy;

	internal Button btnClear;

	internal ToggleButton togAutoRefresh;

	internal ToggleButton togScrollToEnd;

	internal TextBox txtMsg;

	internal MenuItem menuMsgViewSelectAll;

	internal MenuItem menuMsgViewCopy;

	internal MenuItem menuMsgViewCopyAll;

	internal MenuItem menuMsgViewClear;

	private bool _contentLoaded;

	public MsgView()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected O, but got Unknown
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Expected O, but got Unknown
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Expected O, but got Unknown
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected O, but got Unknown
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Expected O, but got Unknown
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Expected O, but got Unknown
		InitializeComponent();
		this.WhenActivated<MsgView>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.Bind(base.ViewModel, (MsgViewModel vm) => vm.MsgFilter, (MsgView v) => v.cmbMsgFilter.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (MsgViewModel vm) => vm.AutoRefresh, (MsgView v) => v.togAutoRefresh.IsChecked).DisposeWith(disposables);
			base.ViewModel.ShowMsgInteraction.RegisterHandler(delegate(IInteractionContext<string, RxVoid> interaction)
			{
				string input = interaction.Input;
				ShowMsg(input);
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
		});
		((ButtonBase)btnCopy).Click += new RoutedEventHandler(menuMsgViewCopyAll_Click);
		((ButtonBase)btnClear).Click += new RoutedEventHandler(menuMsgViewClear_Click);
		menuMsgViewSelectAll.Click += new RoutedEventHandler(menuMsgViewSelectAll_Click);
		menuMsgViewCopy.Click += new RoutedEventHandler(menuMsgViewCopy_Click);
		menuMsgViewCopyAll.Click += new RoutedEventHandler(menuMsgViewCopyAll_Click);
		menuMsgViewClear.Click += new RoutedEventHandler(menuMsgViewClear_Click);
		((ItemsControl)cmbMsgFilter).ItemsSource = Global.PresetMsgFilters;
	}

	private void ShowMsg(object msg)
	{
		if (txtMsg.LineCount > base.ViewModel?.NumMaxMsg)
		{
			ClearMsg();
		}
		((TextBoxBase)txtMsg).AppendText(msg.ToString());
		if (togScrollToEnd.IsChecked ?? true)
		{
			((TextBoxBase)txtMsg).ScrollToEnd();
		}
	}

	public void ClearMsg()
	{
		txtMsg.Clear();
		((TextBoxBase)txtMsg).AppendText("----- Message cleared -----\n");
	}

	private void menuMsgViewSelectAll_Click(object sender, RoutedEventArgs e)
	{
		((UIElement)txtMsg).Focus();
		((TextBoxBase)txtMsg).SelectAll();
	}

	private void menuMsgViewCopy_Click(object sender, RoutedEventArgs e)
	{
		WindowsUtils.SetClipboardData(txtMsg.SelectedText.TrimEx());
	}

	private void menuMsgViewCopyAll_Click(object sender, RoutedEventArgs e)
	{
		WindowsUtils.SetClipboardData(txtMsg.Text);
	}

	private void menuMsgViewClear_Click(object sender, RoutedEventArgs e)
	{
		ClearMsg();
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/msgview.xaml", UriKind.Relative);
			Application.LoadComponent((object)this, uri);
		}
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
			cmbMsgFilter = (ComboBox)target;
			break;
		case 2:
			btnCopy = (Button)target;
			break;
		case 3:
			btnClear = (Button)target;
			break;
		case 4:
			togAutoRefresh = (ToggleButton)target;
			break;
		case 5:
			togScrollToEnd = (ToggleButton)target;
			break;
		case 6:
			txtMsg = (TextBox)target;
			break;
		case 7:
			menuMsgViewSelectAll = (MenuItem)target;
			break;
		case 8:
			menuMsgViewCopy = (MenuItem)target;
			break;
		case 9:
			menuMsgViewCopyAll = (MenuItem)target;
			break;
		case 10:
			menuMsgViewClear = (MenuItem)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
