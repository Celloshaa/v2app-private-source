namespace v2rayN.Views;

public partial class DomainResolverWindow
{
    public DomainResolverWindow(ProfileItem? initialNode = null)
    {
        InitializeComponent();

        ViewModel = new DomainResolverViewModel(initialNode);
        DataContext = ViewModel;

        Loaded += Window_Loaded;
        gridResults.SelectionChanged += (_, _) => UpdateState();
        cmbTargets.SelectionChanged += (_, _) => UpdateState();
        btnRun.Click += async (_, _) => await RunResolver();
        btnCancel.Click += (_, _) => ViewModel.Cancel();
        btnUse.Click += async (_, _) => await ApplySelected();
        btnClose.Click += (_, _) => Close();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await ViewModel.InitializeAsync();
        UpdateState();
    }

    private async Task RunResolver()
    {
        try
        {
            btnRun.IsEnabled = false;
            btnCancel.IsEnabled = true;
            await ViewModel.RunAsync();
        }
        catch (Exception ex)
        {
            ViewModel.StatusText = ex.Message;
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
            await ViewModel.ApplySelectedAsync();
        }
        catch (Exception ex)
        {
            ViewModel.StatusText = ex.Message;
        }
        finally
        {
            UpdateState();
        }
    }

    private void UpdateState()
    {
        btnRun.IsEnabled = !ViewModel.IsTesting && ViewModel.SelectedTarget is not null;
        btnCancel.IsEnabled = ViewModel.IsTesting;
        btnUse.IsEnabled = ViewModel.SelectedResult is
        {
            Status: DomainCandidateStatus.Pass,
            FullVerified: true
        };
    }
}
