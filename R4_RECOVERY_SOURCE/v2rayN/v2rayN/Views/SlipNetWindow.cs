using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.Common;
using ServiceLib.ViewModels;
using v2rayN.Base;

namespace v2rayN.Views;

public class SlipNetWindow : WindowBase<SlipNetViewModel>, IComponentConnector
{
	private bool _revealed;

	internal Button btnSave;

	internal Button btnClose;

	internal TextBox txtMaskedUri;

	internal TextBox txtRawUri;

	internal Button btnReveal;

	internal Button btnCopy;

	internal Button btnScan;

	internal Button btnCancelScan;

	internal Button btnCopyConnectCommand;

	internal Button btnCopyScanCommand;

	private bool _contentLoaded;

	public SlipNetWindow()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected O, but got Unknown
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Expected O, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Expected O, but got Unknown
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected O, but got Unknown
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Expected O, but got Unknown
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Expected O, but got Unknown
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected O, but got Unknown
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Expected O, but got Unknown
		InitializeComponent();
		((ButtonBase)btnReveal).Click += (RoutedEventHandler)delegate
		{
			ToggleReveal();
		};
		((ButtonBase)btnCopy).Click += (RoutedEventHandler)delegate
		{
			CopyText(base.ViewModel.RawUri, "SlipNet configuration copied.");
		};
		((ButtonBase)btnCopyConnectCommand).Click += (RoutedEventHandler)delegate
		{
			CopyText(base.ViewModel.ConnectCommandPreview, "Masked connect command copied.");
		};
		((ButtonBase)btnCopyScanCommand).Click += (RoutedEventHandler)delegate
		{
			CopyText(base.ViewModel.ScanCommandPreview, "Masked scan command copied.");
		};
		((ButtonBase)btnSave).Click += (RoutedEventHandler)async delegate
		{
			await base.ViewModel.SaveAsync();
		};
		((ButtonBase)btnScan).Click += (RoutedEventHandler)async delegate
		{
			await RunScannerAsync();
		};
		((ButtonBase)btnCancelScan).Click += (RoutedEventHandler)async delegate
		{
			await base.ViewModel.CancelScannerAsync();
		};
		((ButtonBase)btnClose).Click += (RoutedEventHandler)delegate
		{
			((Window)this).Close();
		};
		((FrameworkElement)this).Loaded += (RoutedEventHandler)delegate
		{
			((FrameworkElement)this).DataContext = base.ViewModel;
			UpdateScannerState();
		};
		this.WhenActivated<SlipNetWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.WhenAnyValue((SlipNetWindow v) => v.ViewModel.IsScanning).Subscribe(delegate
			{
				UpdateScannerState();
			}).DisposeWith(disposables);
		});
	}

	private void ToggleReveal()
	{
		_revealed = !_revealed;
		((UIElement)txtRawUri).Visibility = (Visibility)((!_revealed) ? 2 : 0);
		((UIElement)txtMaskedUri).Visibility = (Visibility)(_revealed ? 2 : 0);
		((ContentControl)btnReveal).Content = (_revealed ? "Hide" : "Reveal");
		if (_revealed)
		{
			((UIElement)txtRawUri).Focus();
		}
	}

	private void CopyText(string? value, string successMessage)
	{
		if (value.IsNullOrEmpty())
		{
			return;
		}
		try
		{
			Clipboard.SetText(value);
			base.ViewModel.StatusText = successMessage;
		}
		catch (Exception ex)
		{
			base.ViewModel.StatusText = "Clipboard unavailable (" + ex.GetType().Name + ").";
		}
	}

	private async Task RunScannerAsync()
	{
		try
		{
			((UIElement)btnScan).IsEnabled = false;
			((UIElement)btnCancelScan).IsEnabled = true;
			await base.ViewModel.RunScannerAsync();
		}
		catch (Exception ex)
		{
			base.ViewModel.StatusText = ex.Message;
		}
		finally
		{
			UpdateScannerState();
		}
	}

	private void UpdateScannerState()
	{
		((UIElement)btnScan).IsEnabled = !base.ViewModel.IsScanning;
		((UIElement)btnCancelScan).IsEnabled = base.ViewModel.IsScanning;
		((UIElement)btnSave).IsEnabled = !base.ViewModel.IsScanning;
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/slipnetwindow.xaml", UriKind.Relative);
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
			btnSave = (Button)target;
			break;
		case 2:
			btnClose = (Button)target;
			break;
		case 3:
			txtMaskedUri = (TextBox)target;
			break;
		case 4:
			txtRawUri = (TextBox)target;
			break;
		case 5:
			btnReveal = (Button)target;
			break;
		case 6:
			btnCopy = (Button)target;
			break;
		case 7:
			btnScan = (Button)target;
			break;
		case 8:
			btnCancelScan = (Button)target;
			break;
		case 9:
			btnCopyConnectCommand = (Button)target;
			break;
		case 10:
			btnCopyScanCommand = (Button)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
