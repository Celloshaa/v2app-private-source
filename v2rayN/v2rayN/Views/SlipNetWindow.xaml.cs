namespace v2rayN.Views;

public partial class SlipNetWindow
{
    private bool _revealed;

    public SlipNetWindow()
    {
        InitializeComponent();

        btnReveal.Click += (_, _) => ToggleReveal();
        btnCopy.Click += (_, _) => CopyText(ViewModel.RawUri, "SlipNet configuration copied.");
        btnCopyConnectCommand.Click += (_, _) => CopyText(ViewModel.ConnectCommandPreview, "Masked connect command copied.");
        btnCopyScanCommand.Click += (_, _) => CopyText(ViewModel.ScanCommandPreview, "Masked scan command copied.");
        btnSave.Click += async (_, _) => await ViewModel.SaveAsync();
        btnScan.Click += async (_, _) => await RunScannerAsync();
        btnCancelScan.Click += async (_, _) => await ViewModel.CancelScannerAsync();
        btnClose.Click += (_, _) => Close();
        Loaded += (_, _) =>
        {
            DataContext = ViewModel;
            UpdateScannerState();
        };

        this.WhenActivated(disposables =>
        {
            this.WhenAnyValue(v => v.ViewModel.IsScanning)
                .Subscribe(_ => UpdateScannerState())
                .DisposeWith(disposables);
        });
    }

    private void ToggleReveal()
    {
        _revealed = !_revealed;
        txtRawUri.Visibility = _revealed ? Visibility.Visible : Visibility.Collapsed;
        txtMaskedUri.Visibility = _revealed ? Visibility.Collapsed : Visibility.Visible;
        btnReveal.Content = _revealed ? "Hide" : "Reveal";
        if (_revealed)
        {
            txtRawUri.Focus();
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
            Clipboard.SetText(value!);
            ViewModel.StatusText = successMessage;
        }
        catch (Exception ex)
        {
            ViewModel.StatusText = $"Clipboard unavailable ({ex.GetType().Name}).";
        }
    }

    private async Task RunScannerAsync()
    {
        try
        {
            btnScan.IsEnabled = false;
            btnCancelScan.IsEnabled = true;
            await ViewModel.RunScannerAsync();
        }
        catch (Exception ex)
        {
            ViewModel.StatusText = ex.Message;
        }
        finally
        {
            UpdateScannerState();
        }
    }

    private void UpdateScannerState()
    {
        btnScan.IsEnabled = !ViewModel.IsScanning;
        btnCancelScan.IsEnabled = ViewModel.IsScanning;
        btnSave.IsEnabled = !ViewModel.IsScanning;
    }
}
