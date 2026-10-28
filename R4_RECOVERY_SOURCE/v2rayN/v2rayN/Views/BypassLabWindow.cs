using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.ViewModels;
using v2rayN.Base;

namespace v2rayN.Views;

public class BypassLabWindow : WindowBase<BypassLabViewModel>, IComponentConnector, IStyleConnector
{
	private readonly bool _openTestTab;

	internal Button btnClose;

	internal TabControl tabs;

	internal Button btnTestAllConnections;

	internal Button btnConnectBest;

	internal Button btnStopConnection;

	internal Button btnCancelMatrix;

	internal ItemsControl lstConnectionNodes;

	internal Button btnNew;

	internal Button btnImportJson;

	internal ListBox lstProfiles;

	internal Grid gridProfileEditor;

	internal TextBox txtName;

	internal TextBox txtPayload;

	internal TextBox txtL7;

	internal TextBox txtPositions;

	internal TextBox txtRepeats;

	internal ComboBox cmbIpId;

	internal ComboBox cmbPortMode;

	internal TextBox txtFixedPort;

	internal ComboBox cmbAddressFamily;

	internal ComboBox cmbDestinationScope;

	internal ComboBox cmbInterface;

	internal Button btnSave;

	internal Button btnDelete;

	internal Button btnCopyJson;

	internal Button btnUseProfile;

	internal Button btnRunTests;

	internal Button btnCancelTests;

	internal DataGrid gridResults;

	internal Button btnUseResult;

	internal Button btnUseDirect;

	private bool _contentLoaded;

	public BypassLabWindow(bool openTestTab = false)
	{
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Expected O, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Expected O, but got Unknown
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Expected O, but got Unknown
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Expected O, but got Unknown
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Expected O, but got Unknown
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Expected O, but got Unknown
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Expected O, but got Unknown
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Expected O, but got Unknown
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Expected O, but got Unknown
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Expected O, but got Unknown
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Expected O, but got Unknown
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Expected O, but got Unknown
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Expected O, but got Unknown
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Expected O, but got Unknown
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Expected O, but got Unknown
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Expected O, but got Unknown
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Expected O, but got Unknown
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Expected O, but got Unknown
		_openTestTab = openTestTab;
		InitializeComponent();
		base.ViewModel = new BypassLabViewModel();
		((FrameworkElement)this).DataContext = base.ViewModel;
		((ItemsControl)cmbIpId).ItemsSource = new string[3] { "rnd", "seq", "zero" };
		((ItemsControl)cmbPortMode).ItemsSource = new string[2] { "node", "fixed" };
		((ItemsControl)cmbAddressFamily).ItemsSource = new string[3] { "ipv4", "ipv6", "dual" };
		((ItemsControl)cmbDestinationScope).ItemsSource = new string[2] { "node", "all" };
		((FrameworkElement)this).Loaded += new RoutedEventHandler(Window_Loaded);
		((Selector)lstProfiles).SelectionChanged += (SelectionChangedEventHandler)delegate
		{
			UpdateEditorState();
		};
		((Selector)gridResults).SelectionChanged += (SelectionChangedEventHandler)delegate
		{
			UpdateResultState();
		};
		((ButtonBase)btnNew).Click += (RoutedEventHandler)delegate
		{
			base.ViewModel.NewCustomProfile();
			UpdateEditorState();
		};
		((ButtonBase)btnSave).Click += (RoutedEventHandler)delegate
		{
			RunUiAction(() => base.ViewModel.SaveSelectedProfile());
		};
		((ButtonBase)btnDelete).Click += (RoutedEventHandler)delegate
		{
			RunUiAction(() => base.ViewModel.DeleteSelectedProfile());
		};
		((ButtonBase)btnCopyJson).Click += (RoutedEventHandler)delegate
		{
			RunUiAction(delegate
			{
				Clipboard.SetText(base.ViewModel.ExportSelectedProfile());
				base.ViewModel.StatusText = "Custom profile JSON copied to clipboard.";
			});
		};
		((ButtonBase)btnImportJson).Click += (RoutedEventHandler)delegate
		{
			RunUiAction(delegate
			{
				if (!Clipboard.ContainsText())
				{
					throw new InvalidOperationException("Clipboard does not contain a Zapret2 profile JSON.");
				}
				base.ViewModel.ImportProfile(Clipboard.GetText());
				UpdateEditorState();
			});
		};
		((ButtonBase)btnUseProfile).Click += (RoutedEventHandler)delegate
		{
			RunUiAction(base.ViewModel.UseSelectedProfile);
		};
		((ButtonBase)btnRunTests).Click += (RoutedEventHandler)async delegate
		{
			await RunTests();
		};
		((ButtonBase)btnCancelTests).Click += (RoutedEventHandler)delegate
		{
			base.ViewModel.CancelTests();
		};
		((ButtonBase)btnUseResult).Click += (RoutedEventHandler)delegate
		{
			RunUiAction(base.ViewModel.UseSelectedResult);
		};
		((ButtonBase)btnUseDirect).Click += (RoutedEventHandler)delegate
		{
			RunUiAction(base.ViewModel.UseDirect);
		};
		((ButtonBase)btnTestAllConnections).Click += (RoutedEventHandler)async delegate
		{
			await RunAllConnections();
		};
		((ButtonBase)btnCancelMatrix).Click += (RoutedEventHandler)delegate
		{
			base.ViewModel.CancelTests();
		};
		((ButtonBase)btnConnectBest).Click += (RoutedEventHandler)async delegate
		{
			await RunMatrixAction(base.ViewModel.ConnectBestAsync);
		};
		((ButtonBase)btnStopConnection).Click += (RoutedEventHandler)async delegate
		{
			await RunMatrixAction(base.ViewModel.StopConnectionAsync);
		};
		((ButtonBase)btnClose).Click += (RoutedEventHandler)delegate
		{
			((Window)this).Close();
		};
	}

	private async void Window_Loaded(object sender, RoutedEventArgs e)
	{
		await base.ViewModel.InitializeAsync();
		((Selector)tabs).SelectedIndex = ((!_openTestTab) ? 1 : 0);
		UpdateEditorState();
		UpdateResultState();
	}

	private async Task RunTests()
	{
		try
		{
			((UIElement)btnRunTests).IsEnabled = false;
			await base.ViewModel.RunTestsAsync();
		}
		catch (Exception ex)
		{
			base.ViewModel.StatusText = ex.Message;
		}
		finally
		{
			((UIElement)btnRunTests).IsEnabled = true;
			UpdateResultState();
		}
	}

	private async Task RunAllConnections()
	{
		await RunMatrixAction(async delegate
		{
			((UIElement)btnTestAllConnections).IsEnabled = false;
			((UIElement)btnCancelMatrix).IsEnabled = true;
			await base.ViewModel.RunAllConnectionsAsync();
		});
	}

	private async void TestConfig_Click(object sender, RoutedEventArgs e)
	{
		Button val = (Button)((sender is Button) ? sender : null);
		if (val == null)
		{
			return;
		}
		object dataContext = ((FrameworkElement)val).DataContext;
		ConnectionLabNodeItem node = dataContext as ConnectionLabNodeItem;
		if (node != null)
		{
			await RunMatrixAction(async delegate
			{
				await base.ViewModel.RunConfigConnectionsAsync(node.NodeId);
			});
		}
	}

	private async void UseStrategy_Click(object sender, RoutedEventArgs e)
	{
		Button val = (Button)((sender is Button) ? sender : null);
		if (val == null)
		{
			return;
		}
		object dataContext = ((FrameworkElement)val).DataContext;
		ConnectionLabStrategyItem strategy = dataContext as ConnectionLabStrategyItem;
		if (strategy != null)
		{
			await RunMatrixAction(async delegate
			{
				await base.ViewModel.UseConnectionAsync(strategy.NodeId, strategy.StrategyId);
			});
		}
	}

	private async void Domain_Click(object sender, RoutedEventArgs e)
	{
		Button val = (Button)((sender is Button) ? sender : null);
		if (val != null && ((FrameworkElement)val).DataContext is ConnectionLabNodeItem connectionLabNodeItem)
		{
			ProfileItem profileItem = await AppManager.Instance.GetProfileItem(connectionLabNodeItem.NodeId);
			if (profileItem == null)
			{
				base.ViewModel.StatusText = "Configuration no longer exists.";
				return;
			}
			await AppManager.Instance.WindowDialog.ShowDialogAsync(new DomainResolverViewModel(profileItem));
			await base.ViewModel.RefreshConnectionMatrixAsync();
		}
	}

	private async void SlipNet_Click(object sender, RoutedEventArgs e)
	{
		Button val = (Button)((sender is Button) ? sender : null);
		if (val != null && ((FrameworkElement)val).DataContext is ConnectionLabNodeItem connectionLabNodeItem)
		{
			ProfileItem profileItem = await AppManager.Instance.GetProfileItem(connectionLabNodeItem.NodeId);
			if (profileItem == null || profileItem.ConfigType != EConfigType.SlipNet)
			{
				base.ViewModel.StatusText = "SlipNet configuration no longer exists.";
				return;
			}
			await AppManager.Instance.WindowDialog.ShowDialogAsync(new SlipNetViewModel(profileItem));
			await base.ViewModel.RefreshConnectionMatrixAsync();
		}
	}

	private async Task RunMatrixAction(Func<Task> action)
	{
		try
		{
			((UIElement)btnTestAllConnections).IsEnabled = false;
			((UIElement)btnConnectBest).IsEnabled = false;
			((UIElement)btnStopConnection).IsEnabled = false;
			await action();
		}
		catch (Exception ex)
		{
			base.ViewModel.StatusText = ex.Message;
		}
		finally
		{
			((UIElement)btnTestAllConnections).IsEnabled = !base.ViewModel.IsTesting;
			((UIElement)btnCancelMatrix).IsEnabled = base.ViewModel.IsTesting;
			((UIElement)btnConnectBest).IsEnabled = !base.ViewModel.IsTesting;
			((UIElement)btnStopConnection).IsEnabled = !base.ViewModel.IsTesting;
		}
	}

	private void UpdateResultState()
	{
		Button obj = btnUseResult;
		BypassTestResult? selectedResult = base.ViewModel.SelectedResult;
		((UIElement)obj).IsEnabled = (object)selectedResult != null && selectedResult.Status == BypassTestStatus.Pass;
	}

	private void UpdateEditorState()
	{
		Zapret2ProfileDefinition selectedProfile = base.ViewModel.SelectedProfile;
		bool flag = selectedProfile != null && !selectedProfile.IsBuiltIn && selectedProfile.Id != "builtin:direct:v1";
		((UIElement)gridProfileEditor).IsEnabled = flag;
		((UIElement)btnSave).IsEnabled = flag;
		((UIElement)btnDelete).IsEnabled = flag && !selectedProfile.Id.IsNullOrEmpty();
		((UIElement)btnCopyJson).IsEnabled = flag && !selectedProfile.Id.IsNullOrEmpty();
		((UIElement)btnUseProfile).IsEnabled = selectedProfile != null && base.ViewModel.CurrentNode != null && BypassProfileManager.IsCompatible(base.ViewModel.CurrentNode, selectedProfile.Id);
	}

	private void RunUiAction(Action action)
	{
		try
		{
			action();
			UpdateEditorState();
		}
		catch (Exception ex)
		{
			base.ViewModel.StatusText = ex.Message;
		}
	}

	private void RunUiAction<T>(Func<T> action)
	{
		try
		{
			action();
			UpdateEditorState();
		}
		catch (Exception ex)
		{
			base.ViewModel.StatusText = ex.Message;
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/bypasslabwindow.xaml", UriKind.Relative);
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
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Expected O, but got Unknown
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Expected O, but got Unknown
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Expected O, but got Unknown
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Expected O, but got Unknown
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Expected O, but got Unknown
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Expected O, but got Unknown
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Expected O, but got Unknown
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Expected O, but got Unknown
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Expected O, but got Unknown
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Expected O, but got Unknown
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Expected O, but got Unknown
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Expected O, but got Unknown
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Expected O, but got Unknown
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Expected O, but got Unknown
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Expected O, but got Unknown
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Expected O, but got Unknown
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Expected O, but got Unknown
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Expected O, but got Unknown
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Expected O, but got Unknown
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Expected O, but got Unknown
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Expected O, but got Unknown
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Expected O, but got Unknown
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Expected O, but got Unknown
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Expected O, but got Unknown
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Expected O, but got Unknown
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Expected O, but got Unknown
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Expected O, but got Unknown
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Expected O, but got Unknown
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Expected O, but got Unknown
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Expected O, but got Unknown
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			btnClose = (Button)target;
			break;
		case 2:
			tabs = (TabControl)target;
			break;
		case 3:
			btnTestAllConnections = (Button)target;
			break;
		case 4:
			btnConnectBest = (Button)target;
			break;
		case 5:
			btnStopConnection = (Button)target;
			break;
		case 6:
			btnCancelMatrix = (Button)target;
			break;
		case 7:
			lstConnectionNodes = (ItemsControl)target;
			break;
		case 12:
			btnNew = (Button)target;
			break;
		case 13:
			btnImportJson = (Button)target;
			break;
		case 14:
			lstProfiles = (ListBox)target;
			break;
		case 15:
			gridProfileEditor = (Grid)target;
			break;
		case 16:
			txtName = (TextBox)target;
			break;
		case 17:
			txtPayload = (TextBox)target;
			break;
		case 18:
			txtL7 = (TextBox)target;
			break;
		case 19:
			txtPositions = (TextBox)target;
			break;
		case 20:
			txtRepeats = (TextBox)target;
			break;
		case 21:
			cmbIpId = (ComboBox)target;
			break;
		case 22:
			cmbPortMode = (ComboBox)target;
			break;
		case 23:
			txtFixedPort = (TextBox)target;
			break;
		case 24:
			cmbAddressFamily = (ComboBox)target;
			break;
		case 25:
			cmbDestinationScope = (ComboBox)target;
			break;
		case 26:
			cmbInterface = (ComboBox)target;
			break;
		case 27:
			btnSave = (Button)target;
			break;
		case 28:
			btnDelete = (Button)target;
			break;
		case 29:
			btnCopyJson = (Button)target;
			break;
		case 30:
			btnUseProfile = (Button)target;
			break;
		case 31:
			btnRunTests = (Button)target;
			break;
		case 32:
			btnCancelTests = (Button)target;
			break;
		case 33:
			gridResults = (DataGrid)target;
			break;
		case 34:
			btnUseResult = (Button)target;
			break;
		case 35:
			btnUseDirect = (Button)target;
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
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected O, but got Unknown
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Expected O, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected O, but got Unknown
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Expected O, but got Unknown
		switch (connectionId)
		{
		case 8:
			((ButtonBase)(Button)target).Click += new RoutedEventHandler(TestConfig_Click);
			break;
		case 9:
			((ButtonBase)(Button)target).Click += new RoutedEventHandler(Domain_Click);
			break;
		case 10:
			((ButtonBase)(Button)target).Click += new RoutedEventHandler(SlipNet_Click);
			break;
		case 11:
			((ButtonBase)(Button)target).Click += new RoutedEventHandler(UseStrategy_Click);
			break;
		}
	}
}
