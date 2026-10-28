using System;
using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ServiceLib.Common;

namespace v2rayN.Common;

public class QRCodeWindowsUtils
{
	public static ImageSource? GetQRCode(string? strContent)
	{
		if (strContent == null)
		{
			return null;
		}
		try
		{
			byte[] array = QRCodeUtils.GenQRCode(strContent);
			return (array == null) ? null : ByteToImage(array);
		}
		catch (Exception ex)
		{
			Logging.SaveLog("GetQRCode", ex);
			return null;
		}
	}

	public static byte[]? CaptureScreen(Window window)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Expected O, but got Unknown
		checked
		{
			try
			{
				GetDpi(window, out var x, out var y);
				Rect workArea = SystemParameters.WorkArea;
				int num = (int)((Rect)(ref workArea)).Left;
				workArea = SystemParameters.WorkArea;
				int num2 = (int)((Rect)(ref workArea)).Top;
				workArea = SystemParameters.WorkArea;
				int num3 = (int)(((Rect)(ref workArea)).Width / (double)x);
				workArea = SystemParameters.WorkArea;
				int num4 = (int)(((Rect)(ref workArea)).Height / (double)y);
				Bitmap val = new Bitmap(num3, num4);
				try
				{
					Graphics val2 = Graphics.FromImage((Image)(object)val);
					try
					{
						val2.CopyFromScreen(num, num2, 0, 0, ((Image)val).Size, (CopyPixelOperation)13369376);
						return ImageToByte((Image)(object)val);
					}
					finally
					{
						((IDisposable)val2)?.Dispose();
					}
				}
				finally
				{
					((IDisposable)val)?.Dispose();
				}
			}
			catch
			{
				return null;
			}
		}
	}

	private static void GetDpi(Window window, out float x, out float y)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		Graphics val = Graphics.FromHwnd(new WindowInteropHelper(window).EnsureHandle());
		x = 96f / val.DpiX;
		y = 96f / val.DpiY;
	}

	private static ImageSource? ByteToImage(IEnumerable imageData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		object? obj = ((TypeConverter)new ImageSourceConverter()).ConvertFrom((object)imageData);
		return (ImageSource?)((obj is BitmapSource) ? obj : null);
	}

	private static byte[]? ImageToByte(Image img)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Expected O, but got Unknown
		return ((TypeConverter)new ImageConverter()).ConvertTo((object?)img, typeof(byte[])) as byte[];
	}
}
