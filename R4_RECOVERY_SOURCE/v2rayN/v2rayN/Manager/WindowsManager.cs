using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Entities;
using v2rayN.Properties;

namespace v2rayN.Manager;

public sealed class WindowsManager
{
	private static readonly Lazy<WindowsManager> instance = new Lazy<WindowsManager>(() => new WindowsManager());

	private static readonly string _tag = "WindowsHandler";

	public static WindowsManager Instance => instance.Value;

	public async Task<Icon> GetNotifyIcon(Config config)
	{
		try
		{
			int index = (int)config.SystemProxyItem.SysProxyType;
			Icon val = await GetNotifyIcon4Routing(config);
			if (val != null)
			{
				return val;
			}
			string path = Utils.GetPath($"NotifyIcon{checked(index + 1)}.ico");
			if (File.Exists(path))
			{
				return new Icon(path);
			}
			return (Icon)(index switch
			{
				0 => Resources.NotifyIcon1, 
				1 => Resources.NotifyIcon2, 
				2 => Resources.NotifyIcon3, 
				3 => Resources.NotifyIcon4, 
				_ => Resources.NotifyIcon1, 
			});
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			return Resources.NotifyIcon1;
		}
	}

	public ImageSource GetAppIcon(Config config)
	{
		int value = (int)checked(config.SystemProxyItem.SysProxyType + 1);
		return (ImageSource)(object)BitmapFrame.Create(new Uri($"pack://application:,,,/Resources/NotifyIcon{value}.ico", UriKind.RelativeOrAbsolute));
	}

	private async Task<Icon?> GetNotifyIcon4Routing(Config config)
	{
		try
		{
			RoutingItem routingItem = await ConfigHandler.GetDefaultRouting(config);
			if (routingItem == null || routingItem.CustomIcon.IsNullOrEmpty() || !File.Exists(routingItem.CustomIcon))
			{
				return null;
			}
			Color color = ColorTranslator.FromHtml("#3399CC");
			int sysProxyType = (int)config.SystemProxyItem.SysProxyType;
			if (sysProxyType > 0)
			{
				color = (new Color[6]
				{
					Color.Red,
					Color.Purple,
					Color.DarkGreen,
					Color.Orange,
					Color.DarkSlateBlue,
					Color.RoyalBlue
				})[checked(sysProxyType - 1)];
			}
			int num = 128;
			int num2 = 128;
			Bitmap val = new Bitmap(num, num2);
			Graphics val2 = Graphics.FromImage((Image)val);
			SolidBrush val3 = new SolidBrush(color);
			val2.SmoothingMode = (SmoothingMode)4;
			val2.DrawImage((Image)new Bitmap(routingItem.CustomIcon), 0, 0, num, num2);
			val2.FillEllipse((Brush)(object)val3, num / 2, num / 2, num / 2, num / 2);
			Icon result = Icon.FromHandle(val.GetHicon());
			((Brush)val3).Dispose();
			val2.Dispose();
			((Image)val).Dispose();
			return result;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			return null;
		}
	}

	public void RegisterGlobalHotkey(Config config, Action<EGlobalHotkey> handler, Action<bool, string>? update)
	{
		HotkeyManager.Instance.UpdateViewEvent += update;
		HotkeyManager.Instance.HotkeyTriggerEvent += handler;
		HotkeyManager.Instance.Load();
	}
}
