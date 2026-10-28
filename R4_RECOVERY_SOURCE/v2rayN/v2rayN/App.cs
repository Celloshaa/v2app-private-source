using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ReactiveUI;
using ReactiveUI.Builder;
using ServiceLib.Common;
using ServiceLib.Manager;
using ServiceLib.ViewModels;
using v2rayN.Common;
using v2rayN.Manager;
using v2rayN.Views;

namespace v2rayN;

public class App : Application
{
	public static EventWaitHandle ProgramStarted;

	private bool _contentLoaded;

	public App()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		((Application)this).DispatcherUnhandledException += new DispatcherUnhandledExceptionEventHandler(App_DispatcherUnhandledException);
		AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
		TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
	}

	protected override void OnStartup(StartupEventArgs e)
	{
		string md = Utils.GetMd5(Utils.GetExePath());
		bool num = e.Args.Any((string t) => t == "rebootas");
		ProgramStarted = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, md, out var createdNew);
		if (!num && !createdNew)
		{
			ProgramStarted.Set();
			Environment.Exit(0);
			return;
		}
		if (!AppManager.Instance.InitApp())
		{
			UI.Show("Loading GUI configuration file is abnormal,please restart the application" + Environment.NewLine + "加载GUI配置文件异常,请重启应用");
			Environment.Exit(0);
			return;
		}
		AppManager.Instance.WindowDialog = new WindowDialog();
		AppManager.Instance.InitComponents();
		RxAppBuilder.CreateReactiveUIBuilder().WithWpf().BuildApp();
		((Application)this).OnStartup(e);
		MainWindowViewModel mainWindowViewModel = new MainWindowViewModel();
		IViewFor? viewFor = SimpleViewLocator.Instance.ResolveView(mainWindowViewModel);
		viewFor.ViewModel = mainWindowViewModel;
		MainWindow mainWindow = (MainWindow)viewFor;
		((Window)mainWindow).Show();
		((Application)this).MainWindow = (Window)(object)mainWindow;
	}

	private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
	{
		Logging.SaveLog("App_DispatcherUnhandledException", e.Exception);
		e.Handled = true;
	}

	private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
	{
		if (e.ExceptionObject != null)
		{
			Logging.SaveLog("CurrentDomain_UnhandledException", (Exception)e.ExceptionObject);
		}
	}

	private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
	{
		Logging.SaveLog("TaskScheduler_UnobservedTaskException", e.Exception);
	}

	protected override void OnExit(ExitEventArgs e)
	{
		Logging.SaveLog("OnExit");
		((Application)this).OnExit(e);
		Process.GetCurrentProcess().Kill();
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/app.xaml", UriKind.Relative);
			Application.LoadComponent((object)this, uri);
		}
	}

	[STAThread]
	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public static void Main()
	{
		App app = new App();
		app.InitializeComponent();
		((Application)app).Run();
	}
}
