using System.Windows.Controls;
using ReactiveUI;
using v2rayN.Common;

namespace v2rayN.Base;

public static class ViewHost
{
	public static void Show(ContentControl host, object? viewModel)
	{
		if (viewModel == null)
		{
			host.Content = null;
			return;
		}
		IViewFor viewFor = SimpleViewLocator.Instance.ResolveView(viewModel);
		if (viewFor != null)
		{
			viewFor.ViewModel = viewModel;
		}
		host.Content = viewFor;
	}
}
