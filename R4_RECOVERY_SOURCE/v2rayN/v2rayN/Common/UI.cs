using System.Windows;
using Microsoft.Win32;

namespace v2rayN.Common;

internal class UI
{
	private static readonly string caption = "v2rayN";

	public static void Show(string msg)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		MessageBox.Show(msg, caption, (MessageBoxButton)0, (MessageBoxImage)64, (MessageBoxResult)1);
	}

	public static MessageBoxResult ShowYesNo(string msg)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		return MessageBox.Show(msg, caption, (MessageBoxButton)4, (MessageBoxImage)32);
	}

	public static bool? OpenFileDialog(out string fileName, string filter)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected O, but got Unknown
		fileName = string.Empty;
		OpenFileDialog val = new OpenFileDialog
		{
			Multiselect = false,
			Filter = filter
		};
		if (((CommonDialog)val).ShowDialog() != true)
		{
			return false;
		}
		fileName = ((FileDialog)val).FileName;
		return true;
	}

	public static bool? SaveFileDialog(out string fileName, string filter)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		fileName = string.Empty;
		SaveFileDialog val = new SaveFileDialog
		{
			Filter = filter,
			FilterIndex = 2,
			RestoreDirectory = true
		};
		if (((CommonDialog)val).ShowDialog() != true)
		{
			return false;
		}
		fileName = ((FileDialog)val).FileName;
		return true;
	}
}
