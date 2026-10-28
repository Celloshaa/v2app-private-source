using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.ViewModels;
using v2rayN.Base;

namespace v2rayN.Views;

public class DomainResolverWindow : WindowBase<DomainResolverViewModel>, IComponentConnector
{
	internal Button btnClose;

	internal ComboBox cmbTargets;

	internal TextBox txtManualCandidate;

	internal Button btnRun;

	internal Button btnCancel;

	internal DataGrid gridResults;

	internal Button btnUse;

	private bool _contentLoaded;

	public DomainResolverWindow(ProfileItem? initialNode = null)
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
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Expected O, but got Unknown
		InitializeComponent();
		base.ViewModel = new DomainResolverViewModel(initialNode);
		((FrameworkElement)this).DataContext = base.ViewModel;
		((FrameworkElement)this).Loaded += new RoutedEventHandler(Window_Loaded);
		((Selector)gridResults).SelectionChanged += (SelectionChangedEventHandler)delegate
		{
			UpdateState();
		};
		((Selector)cmbTargets).SelectionChanged += (SelectionChangedEventHandler)delegate
		{
			UpdateState();
		};
		((ButtonBase)btnRun).Click += (RoutedEventHandler)async delegate
		{
			await RunResolver();
		};
		((ButtonBase)btnCancel).Click += (RoutedEventHandler)delegate
		{
			base.ViewModel.Cancel();
		};
		((ButtonBase)btnUse).Click += (RoutedEventHandler)async delegate
		{
			await ApplySelected();
		};
		((ButtonBase)btnClose).Click += (RoutedEventHandler)delegate
		{
			((Window)this).Close();
		};
	}

	private async void Window_Loaded(object sender, RoutedEventArgs e)
	{
		await base.ViewModel.InitializeAsync();
		UpdateState();
	}

	private async Task RunResolver()
	{
		try
		{
			((UIElement)btnRun).IsEnabled = false;
			((UIElement)btnCancel).IsEnabled = true;
			await base.ViewModel.RunAsync();
		}
		catch (Exception ex)
		{
			base.ViewModel.StatusText = ex.Message;
		}
		finally
		{
			UpdateState();
		}
	}

	private async Task ApplySelected()
	{
		try
		{
			await base.ViewModel.ApplySelectedAsync();
		}
		catch (Exception ex)
		{
			base.ViewModel.StatusText = ex.Message;
		}
		finally
		{
			UpdateState();
		}
	}

	private void UpdateState()
	{
		((UIElement)btnRun).IsEnabled = !base.ViewModel.IsTesting && base.ViewModel.SelectedTarget != null;
		((UIElement)btnCancel).IsEnabled = base.ViewModel.IsTesting;
		Button obj = btnUse;
		DomainCandidateResult selectedResult = base.ViewModel.SelectedResult;
		((UIElement)obj).IsEnabled = selectedResult != null && selectedResult.Status == DomainCandidateStatus.Pass && selectedResult.FullVerified;
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/domainresolverwindow.xaml", UriKind.Relative);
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
			btnClose = (Button)target;
			break;
		case 2:
			cmbTargets = (ComboBox)target;
			break;
		case 3:
			txtManualCandidate = (TextBox)target;
			break;
		case 4:
			btnRun = (Button)target;
			break;
		case 5:
			btnCancel = (Button)target;
			break;
		case 6:
			gridResults = (DataGrid)target;
			break;
		case 7:
			btnUse = (Button)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
