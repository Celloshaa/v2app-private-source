using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Views;

public class RoutingRuleSettingWindow : WindowBase<RoutingRuleSettingViewModel>, IComponentConnector
{
	internal Button menuRuleAdd;

	internal Button menuImportRulesFromFile;

	internal Button menuImportRulesFromClipboard;

	internal Button menuImportRulesFromUrl;

	internal Button btnSave;

	internal Button btnCancel;

	internal TextBox txtRemarks;

	internal TextBox txtSort;

	internal ComboBox cmbdomainStrategy;

	internal ComboBox cmbdomainStrategy4Singbox;

	internal TextBox txtUrl;

	internal TextBox txtCustomIcon;

	internal Button btnBrowseCustomIcon;

	internal TextBox txtCustomRulesetPath4Singbox;

	internal Button btnBrowseCustomRulesetPath4Singbox;

	internal TabControl tabAdvanced;

	internal DataGrid lstRules;

	internal MenuItem menuRuleAdd2;

	internal MenuItem menuRuleRemove;

	internal MenuItem menuRuleSelectAll;

	internal MenuItem menuRuleExportSelected;

	internal MenuItem menuMoveTop;

	internal MenuItem menuMoveUp;

	internal MenuItem menuMoveDown;

	internal MenuItem menuMoveBottom;

	private bool _contentLoaded;

	public RoutingRuleSettingWindow()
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
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Expected O, but got Unknown
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Expected O, but got Unknown
		InitializeComponent();
		((FrameworkElement)this).Loaded += new RoutedEventHandler(Window_Loaded);
		((UIElement)this).PreviewKeyDown += new KeyEventHandler(RoutingRuleSettingWindow_PreviewKeyDown);
		((Selector)lstRules).SelectionChanged += new SelectionChangedEventHandler(lstRules_SelectionChanged);
		((Control)lstRules).MouseDoubleClick += new MouseButtonEventHandler(LstRules_MouseDoubleClick);
		menuRuleSelectAll.Click += new RoutedEventHandler(menuRuleSelectAll_Click);
		((ButtonBase)btnBrowseCustomIcon).Click += new RoutedEventHandler(btnBrowseCustomIcon_Click);
		((ButtonBase)btnBrowseCustomRulesetPath4Singbox).Click += new RoutedEventHandler(btnBrowseCustomRulesetPath4Singbox_Click);
		((ItemsControl)cmbdomainStrategy).ItemsSource = Global.DomainStrategies.AppendEmpty();
		((ItemsControl)cmbdomainStrategy4Singbox).ItemsSource = Global.DomainStrategies4Sbox;
		this.WhenActivated<RoutingRuleSettingWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.OneWayBind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.RulesItems, (RoutingRuleSettingWindow v) => ((ItemsControl)v.lstRules).ItemsSource).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SelectedSource, (RoutingRuleSettingWindow v) => ((Selector)v.lstRules).SelectedItem).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SelectedRouting.Remarks, (RoutingRuleSettingWindow v) => v.txtRemarks.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SelectedRouting.DomainStrategy, (RoutingRuleSettingWindow v) => v.cmbdomainStrategy.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SelectedRouting.DomainStrategy4Singbox, (RoutingRuleSettingWindow v) => v.cmbdomainStrategy4Singbox.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SelectedRouting.Url, (RoutingRuleSettingWindow v) => v.txtUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SelectedRouting.CustomIcon, (RoutingRuleSettingWindow v) => v.txtCustomIcon.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SelectedRouting.CustomRulesetPath4Singbox, (RoutingRuleSettingWindow v) => v.txtCustomRulesetPath4Singbox.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SelectedRouting.Sort, (RoutingRuleSettingWindow v) => v.txtSort.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.RuleAddCmd, (RoutingRuleSettingWindow v) => v.menuRuleAdd).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.ImportRulesFromFileCmd, (RoutingRuleSettingWindow v) => v.menuImportRulesFromFile).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.ImportRulesFromClipboardCmd, (RoutingRuleSettingWindow v) => v.menuImportRulesFromClipboard).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.ImportRulesFromUrlCmd, (RoutingRuleSettingWindow v) => v.menuImportRulesFromUrl).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.RuleAddCmd, (RoutingRuleSettingWindow v) => v.menuRuleAdd2).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.RuleRemoveCmd, (RoutingRuleSettingWindow v) => v.menuRuleRemove).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.RuleExportSelectedCmd, (RoutingRuleSettingWindow v) => v.menuRuleExportSelected).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.MoveTopCmd, (RoutingRuleSettingWindow v) => v.menuMoveTop).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.MoveUpCmd, (RoutingRuleSettingWindow v) => v.menuMoveUp).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.MoveDownCmd, (RoutingRuleSettingWindow v) => v.menuMoveDown).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.MoveBottomCmd, (RoutingRuleSettingWindow v) => v.menuMoveBottom).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (RoutingRuleSettingViewModel vm) => vm.SaveCmd, (RoutingRuleSettingWindow v) => v.btnSave).DisposeWith(disposables);
			base.ViewModel.ShowYesNoInteraction.RegisterHandler(delegate(IInteractionContext<string, bool> interaction)
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Invalid comparison between Unknown and I4
				bool output = (int)UI.ShowYesNo(interaction.Input) != 7;
				interaction.SetOutput(output);
			}).DisposeWith(disposables);
			base.ViewModel.SetClipboardDataInteraction.RegisterHandler(delegate(IInteractionContext<string, RxVoid> interaction)
			{
				WindowsUtils.SetClipboardData(interaction.Input);
				interaction.SetOutput(RxVoid.Default);
			}).DisposeWith(disposables);
			base.ViewModel.ReadTextFromClipboardInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, string?> interaction)
			{
				string clipboardData = WindowsUtils.GetClipboardData();
				interaction.SetOutput(clipboardData);
			}).DisposeWith(disposables);
			base.ViewModel.BrowseRulesFileInteraction.RegisterHandler(delegate(IInteractionContext<RxVoid, string?> interaction)
			{
				if (UI.OpenFileDialog(out string fileName, "Rules|*.json|All|*.*") != true)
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

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		((UIElement)txtRemarks).Focus();
	}

	private void RoutingRuleSettingWindow_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Invalid comparison between Unknown and I4
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Invalid comparison between Unknown and I4
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Invalid comparison between Unknown and I4
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Invalid comparison between Unknown and I4
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Invalid comparison between Unknown and I4
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Invalid comparison between Unknown and I4
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Invalid comparison between Unknown and I4
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Invalid comparison between Unknown and I4
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Invalid comparison between Unknown and I4
		if (!((UIElement)lstRules).IsKeyboardFocusWithin)
		{
			return;
		}
		if (Keyboard.IsKeyDown((Key)118) || Keyboard.IsKeyDown((Key)119))
		{
			if ((int)e.Key == 44)
			{
				((MultiSelector)lstRules).SelectAll();
			}
			else if ((int)e.Key == 46)
			{
				base.ViewModel?.RuleExportSelectedAsync();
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
					base.ViewModel?.MoveRule(EMove.Bottom);
				}
			}
			else
			{
				base.ViewModel?.RuleRemoveAsync();
			}
		}
		else if ((int)key != 47)
		{
			if ((int)key != 63)
			{
				if ((int)key == 64)
				{
					base.ViewModel?.MoveRule(EMove.Up);
				}
			}
			else
			{
				base.ViewModel?.MoveRule(EMove.Top);
			}
		}
		else
		{
			base.ViewModel?.MoveRule(EMove.Down);
		}
	}

	private void lstRules_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.SelectedSources = ((MultiSelector)lstRules).SelectedItems.Cast<RulesItemModel>().ToList();
		}
	}

	private void LstRules_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		base.ViewModel?.RuleEditAsync(blNew: false);
	}

	private void menuRuleSelectAll_Click(object sender, RoutedEventArgs e)
	{
		((MultiSelector)lstRules).SelectAll();
	}

	private void btnBrowseCustomIcon_Click(object sender, RoutedEventArgs e)
	{
		if (UI.OpenFileDialog(out string fileName, "PNG,ICO|*.png;*.ico") == true)
		{
			txtCustomIcon.Text = fileName;
		}
	}

	private void btnBrowseCustomRulesetPath4Singbox_Click(object sender, RoutedEventArgs e)
	{
		if (UI.OpenFileDialog(out string fileName, "Config|*.json|All|*.*") == true)
		{
			txtCustomRulesetPath4Singbox.Text = fileName;
		}
	}

	private void linkCustomRulesetPath4Singbox(object sender, RoutedEventArgs e)
	{
		ProcUtils.ProcessStart("https://github.com/2dust/v2rayCustomRoutingList/blob/master/singbox_custom_ruleset_example.json");
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/routingrulesettingwindow.xaml", UriKind.Relative);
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
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Expected O, but got Unknown
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Expected O, but got Unknown
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected O, but got Unknown
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Expected O, but got Unknown
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Expected O, but got Unknown
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Expected O, but got Unknown
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Expected O, but got Unknown
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Expected O, but got Unknown
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Expected O, but got Unknown
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Expected O, but got Unknown
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Expected O, but got Unknown
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Expected O, but got Unknown
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Expected O, but got Unknown
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Expected O, but got Unknown
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Expected O, but got Unknown
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Expected O, but got Unknown
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Expected O, but got Unknown
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Expected O, but got Unknown
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Expected O, but got Unknown
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Expected O, but got Unknown
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Expected O, but got Unknown
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Expected O, but got Unknown
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Expected O, but got Unknown
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Expected O, but got Unknown
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Expected O, but got Unknown
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			menuRuleAdd = (Button)target;
			break;
		case 2:
			menuImportRulesFromFile = (Button)target;
			break;
		case 3:
			menuImportRulesFromClipboard = (Button)target;
			break;
		case 4:
			menuImportRulesFromUrl = (Button)target;
			break;
		case 5:
			btnSave = (Button)target;
			break;
		case 6:
			btnCancel = (Button)target;
			break;
		case 7:
			txtRemarks = (TextBox)target;
			break;
		case 8:
			txtSort = (TextBox)target;
			break;
		case 9:
			cmbdomainStrategy = (ComboBox)target;
			break;
		case 10:
			cmbdomainStrategy4Singbox = (ComboBox)target;
			break;
		case 11:
			txtUrl = (TextBox)target;
			break;
		case 12:
			txtCustomIcon = (TextBox)target;
			break;
		case 13:
			btnBrowseCustomIcon = (Button)target;
			break;
		case 14:
			((Hyperlink)target).Click += new RoutedEventHandler(linkCustomRulesetPath4Singbox);
			break;
		case 15:
			txtCustomRulesetPath4Singbox = (TextBox)target;
			break;
		case 16:
			btnBrowseCustomRulesetPath4Singbox = (Button)target;
			break;
		case 17:
			tabAdvanced = (TabControl)target;
			break;
		case 18:
			lstRules = (DataGrid)target;
			break;
		case 19:
			menuRuleAdd2 = (MenuItem)target;
			break;
		case 20:
			menuRuleRemove = (MenuItem)target;
			break;
		case 21:
			menuRuleSelectAll = (MenuItem)target;
			break;
		case 22:
			menuRuleExportSelected = (MenuItem)target;
			break;
		case 23:
			menuMoveTop = (MenuItem)target;
			break;
		case 24:
			menuMoveUp = (MenuItem)target;
			break;
		case 25:
			menuMoveDown = (MenuItem)target;
			break;
		case 26:
			menuMoveBottom = (MenuItem)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
