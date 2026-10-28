using System;
using System.Windows;
using ReactiveUI;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;

namespace v2rayN.Base;

public class WindowBase<TViewModel> : ReactiveWindow<TViewModel> where TViewModel : class
{
	public WindowBase()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected O, but got Unknown
		((FrameworkElement)this).Loaded += new RoutedEventHandler(OnLoaded);
	}

	protected virtual void OnLoaded(object? sender, RoutedEventArgs e)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			WindowSizeItem windowSizeItem = ConfigHandler.GetWindowSizeItem(AppManager.Instance.Config, ((object)this).GetType().Name);
			if (windowSizeItem != null)
			{
				double val = windowSizeItem.Width;
				Rect workArea = SystemParameters.WorkArea;
				((FrameworkElement)this).Width = Math.Min(val, ((Rect)(ref workArea)).Width);
				double val2 = windowSizeItem.Height;
				workArea = SystemParameters.WorkArea;
				((FrameworkElement)this).Height = Math.Min(val2, ((Rect)(ref workArea)).Height);
				workArea = SystemParameters.WorkArea;
				double left = ((Rect)(ref workArea)).Left;
				workArea = SystemParameters.WorkArea;
				((Window)this).Left = left + (((Rect)(ref workArea)).Width - ((FrameworkElement)this).Width) / 2.0;
				workArea = SystemParameters.WorkArea;
				double top = ((Rect)(ref workArea)).Top;
				workArea = SystemParameters.WorkArea;
				((Window)this).Top = top + (((Rect)(ref workArea)).Height - ((FrameworkElement)this).Height) / 2.0;
			}
		}
		catch
		{
		}
	}

	protected override void OnClosed(EventArgs e)
	{
		((Window)this).OnClosed(e);
		try
		{
			ConfigHandler.SaveWindowSizeItem(AppManager.Instance.Config, ((object)this).GetType().Name, ((FrameworkElement)this).Width, ((FrameworkElement)this).Height);
		}
		catch
		{
		}
	}
}
