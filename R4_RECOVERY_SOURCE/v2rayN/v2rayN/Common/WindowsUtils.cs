using System;
using System.CodeDom.Compiler;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using ServiceLib.Common;

namespace v2rayN.Common;

internal static class WindowsUtils
{
	[Flags]
	public enum DWMWINDOWATTRIBUTE : uint
	{
		DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 0x13u,
		DWMWA_USE_IMMERSIVE_DARK_MODE = 0x14u
	}

	private static readonly string _tag = "WindowsUtils";

	public static string? GetClipboardData()
	{
		string result = string.Empty;
		try
		{
			IDataObject dataObject = Clipboard.GetDataObject();
			if (dataObject != null && dataObject.GetDataPresent(DataFormats.UnicodeText))
			{
				result = dataObject.GetData(DataFormats.UnicodeText)?.ToString();
			}
			return result;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			return result;
		}
	}

	public static void SetClipboardData(string strData)
	{
		try
		{
			Clipboard.SetText(strData);
		}
		catch
		{
		}
	}

	[LibraryImport("dwmapi.dll")]
	[GeneratedCode("Microsoft.Interop.LibraryImportGenerator", "10.0.15.504")]
	[SkipLocalsInit]
	public unsafe static int DwmSetWindowAttribute(nint hwnd, DWMWINDOWATTRIBUTE attribute, ref int attributeValue, uint attributeSize)
	{
		int result;
		fixed (int* _attributeValue_native = &attributeValue)
		{
			result = __PInvoke(hwnd, attribute, _attributeValue_native, attributeSize);
		}
		return result;
		[DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, DWMWINDOWATTRIBUTE __attribute_native, int* __attributeValue_native, uint __attributeSize_native);
	}

	public static ImageSource IconToImageSource(Icon icon)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		return (ImageSource)(object)Imaging.CreateBitmapSourceFromHIcon(icon.Handle, new Int32Rect(0, 0, icon.Width, icon.Height), BitmapSizeOptions.FromEmptyOptions());
	}

	public static void SetDarkBorder(Window window, string? theme)
	{
		bool flag = theme == "Dark" || (!(theme == "Light") && IsDarkTheme());
		bool dark = flag;
		SetDarkBorder(window, dark);
	}

	private static void SetDarkBorder(Window window, bool dark)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		IntPtr hwnd = new WindowInteropHelper(window).EnsureHandle();
		int attributeValue = (dark ? 1 : 0);
		uint attributeSize = checked((uint)Marshal.SizeOf(attributeValue));
		DwmSetWindowAttribute(hwnd, DWMWINDOWATTRIBUTE.DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref attributeValue, attributeSize);
		DwmSetWindowAttribute(hwnd, DWMWINDOWATTRIBUTE.DWMWA_USE_IMMERSIVE_DARK_MODE, ref attributeValue, attributeSize);
	}

	private static bool IsDarkTheme()
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
		return (registryKey?.GetValue("AppsUseLightTheme"))?.ToString().ToInt() == 0;
	}
}
