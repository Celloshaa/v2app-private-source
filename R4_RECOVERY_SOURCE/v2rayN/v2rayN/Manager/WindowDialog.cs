using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ReactiveUI;
using ServiceLib.Base;
using v2rayN.Base;
using v2rayN.Common;

namespace v2rayN.Manager;

public class WindowDialog : IWindowDialog
{
	public Task<bool> ShowDialogAsync<TViewModel>(TViewModel vm) where TViewModel : class
	{
		Window mainWindow = Application.Current.MainWindow;
		IViewFor viewFor = SimpleViewLocator.Instance.ResolveView(vm);
		WindowBase<TViewModel> window = viewFor as WindowBase<TViewModel>;
		if (window == null)
		{
			return Task.FromResult(result: false);
		}
		((Window)window).Owner = mainWindow;
		window.ViewModel = vm;
		if (vm is ICloseable closeable)
		{
			closeable.RequestClose += delegate
			{
				Dispatch(delegate
				{
					((Window)window).DialogResult = true;
				});
			};
		}
		return Task.FromResult(((Window)window).ShowDialog() == true);
	}

	private static void Dispatch(Action action)
	{
		((DispatcherObject)Application.Current).Dispatcher.Invoke(action);
	}
}
