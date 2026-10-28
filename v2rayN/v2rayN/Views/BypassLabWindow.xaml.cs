using System.Windows;
using System.Windows.Controls;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.ViewModels;

namespace v2rayN.Views;

public partial class BypassLabWindow
{
    private readonly bool _openTestTab;

    public BypassLabWindow(bool openTestTab = false)
    {
        _openTestTab = openTestTab;
        InitializeComponent();

        ViewModel = new BypassLabViewModel();
        DataContext = ViewModel;

        cmbIpId.ItemsSource = new[] { "rnd", "seq", "zero" };
        cmbPortMode.ItemsSource = new[] { "node", "fixed" };
        cmbAddressFamily.ItemsSource = new[] { "ipv4", "ipv6", "dual" };
        cmbDestinationScope.ItemsSource = new[] { "node", "all" };

        Loaded += Window_Loaded;
        lstProfiles.SelectionChanged += (_, _) => UpdateEditorState();
        gridResults.SelectionChanged += (_, _) => UpdateResultState();

        btnNew.Click += (_, _) =>
        {
            ViewModel.NewCustomProfile();
            UpdateEditorState();
        };
        btnSave.Click += (_, _) => RunUiAction(() => ViewModel.SaveSelectedProfile());
        btnDelete.Click += (_, _) => RunUiAction(() => ViewModel.DeleteSelectedProfile());
        btnCopyJson.Click += (_, _) => RunUiAction(() =>
        {
            Clipboard.SetText(ViewModel.ExportSelectedProfile());
            ViewModel.StatusText = "Custom profile JSON copied to clipboard.";
        });
        btnImportJson.Click += (_, _) => RunUiAction(() =>
        {
            if (!Clipboard.ContainsText())
            {
                throw new InvalidOperationException("Clipboard does not contain a Zapret2 profile JSON.");
            }

            ViewModel.ImportProfile(Clipboard.GetText());
            UpdateEditorState();
        });
        btnUseProfile.Click += (_, _) => RunUiAction(ViewModel.UseSelectedProfile);

        btnRunTests.Click += async (_, _) => await RunTests();
        btnCancelTests.Click += (_, _) => ViewModel.CancelTests();
        btnUseResult.Click += (_, _) => RunUiAction(ViewModel.UseSelectedResult);
        btnUseDirect.Click += (_, _) => RunUiAction(ViewModel.UseDirect);

        btnTestAllConnections.Click += async (_, _) => await RunAllConnections();
        btnCancelMatrix.Click += (_, _) => ViewModel.CancelTests();
        btnConnectBest.Click += async (_, _) => await RunMatrixAction(ViewModel.ConnectBestAsync);
        btnStopConnection.Click += async (_, _) => await RunMatrixAction(ViewModel.StopConnectionAsync);
        btnClose.Click += (_, _) => Close();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await ViewModel.InitializeAsync();
        tabs.SelectedIndex = _openTestTab ? 0 : 1;
        UpdateEditorState();
        UpdateResultState();
    }

    private async Task RunTests()
    {
        try
        {
            btnRunTests.IsEnabled = false;
            await ViewModel.RunTestsAsync();
        }
        catch (Exception ex)
        {
            ViewModel.StatusText = ex.Message;
        }
        finally
        {
            btnRunTests.IsEnabled = true;
            UpdateResultState();
        }
    }

    private async Task RunAllConnections()
    {
        await RunMatrixAction(async () =>
        {
            btnTestAllConnections.IsEnabled = false;
            btnCancelMatrix.IsEnabled = true;
            await ViewModel.RunAllConnectionsAsync();
        });
    }

    private async void TestConfig_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ConnectionLabNodeItem node })
        {
            return;
        }

        await RunMatrixAction(async () => await ViewModel.RunConfigConnectionsAsync(node.NodeId));
    }

    private async void UseStrategy_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ConnectionLabStrategyItem strategy })
        {
            return;
        }

        await RunMatrixAction(async () => await ViewModel.UseConnectionAsync(strategy.NodeId, strategy.StrategyId));
    }

    private async void Domain_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ConnectionLabNodeItem node })
        {
            return;
        }

        var profile = await AppManager.Instance.GetProfileItem(node.NodeId);
        if (profile is null)
        {
            ViewModel.StatusText = "Configuration no longer exists.";
            return;
        }

        await AppManager.Instance.WindowDialog.ShowDialogAsync(new DomainResolverViewModel(profile));
        await ViewModel.RefreshConnectionMatrixAsync();
    }

    private async void SlipNet_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ConnectionLabNodeItem node })
        {
            return;
        }

        var profile = await AppManager.Instance.GetProfileItem(node.NodeId);
        if (profile is null || profile.ConfigType != EConfigType.SlipNet)
        {
            ViewModel.StatusText = "SlipNet configuration no longer exists.";
            return;
        }

        await AppManager.Instance.WindowDialog.ShowDialogAsync(new SlipNetViewModel(profile));
        await ViewModel.RefreshConnectionMatrixAsync();
    }

    private async Task RunMatrixAction(Func<Task> action)
    {
        try
        {
            btnTestAllConnections.IsEnabled = false;
            btnConnectBest.IsEnabled = false;
            btnStopConnection.IsEnabled = false;
            await action();
        }
        catch (Exception ex)
        {
            ViewModel.StatusText = ex.Message;
        }
        finally
        {
            btnTestAllConnections.IsEnabled = !ViewModel.IsTesting;
            btnCancelMatrix.IsEnabled = ViewModel.IsTesting;
            btnConnectBest.IsEnabled = !ViewModel.IsTesting;
            btnStopConnection.IsEnabled = !ViewModel.IsTesting;
        }
    }

    private void UpdateResultState()
    {
        btnUseResult.IsEnabled = ViewModel.SelectedResult?.Status == BypassTestStatus.Pass;
    }

    private void UpdateEditorState()
    {
        var selected = ViewModel.SelectedProfile;
        var editable = selected is not null
            && !selected.IsBuiltIn
            && selected.Id != BypassProfileManager.DirectProfileId;

        gridProfileEditor.IsEnabled = editable;
        btnSave.IsEnabled = editable;
        btnDelete.IsEnabled = editable && !selected!.Id.IsNullOrEmpty();
        btnCopyJson.IsEnabled = editable && !selected!.Id.IsNullOrEmpty();
        btnUseProfile.IsEnabled = selected is not null
            && ViewModel.CurrentNode is not null
            && BypassProfileManager.IsCompatible(ViewModel.CurrentNode, selected.Id);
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
            ViewModel.StatusText = ex.Message;
        }
    }

    private void RunUiAction<T>(Func<T> action)
    {
        try
        {
            _ = action();
            UpdateEditorState();
        }
        catch (Exception ex)
        {
            ViewModel.StatusText = ex.Message;
        }
    }
}
