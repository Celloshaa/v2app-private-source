using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;

namespace ServiceLib.Handler.SysProxy;

public static class SysProxyHandler
{
	private static readonly string _tag = "SysProxyHandler";

	private static readonly Lazy<PacManager> _pacManager = new Lazy<PacManager>(() => new PacManager());

	public static async Task<bool> UpdateSysProxy(Config config, bool forceDisable)
	{
		ESysProxyType type = config.SystemProxyItem.SysProxyType;
		if (forceDisable && type != ESysProxyType.Unchanged)
		{
			type = ESysProxyType.ForcedClear;
		}
		try
		{
			int localPort = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
			if (localPort <= 0)
			{
				return false;
			}
			switch (type)
			{
			case ESysProxyType.ForcedChange:
				if (Utils.IsWindows())
				{
					var (strProxy, exceptions) = GetWindowsProxyString(config, localPort);
					ProxySettingWindows.SetProxy(strProxy, exceptions, 2);
				}
				else if (Utils.IsLinux())
				{
					string exceptions2 = SanitizeExceptions(config);
					await ProxySettingLinux.SetProxy("127.0.0.1", localPort, exceptions2);
				}
				else if (Utils.IsMacOS())
				{
					string exceptions3 = SanitizeExceptions(config);
					await ProxySettingOSX.SetProxy("127.0.0.1", localPort, exceptions3);
				}
				break;
			case ESysProxyType.ForcedClear:
				if (Utils.IsWindows())
				{
					ProxySettingWindows.UnsetProxy();
				}
				else if (Utils.IsLinux())
				{
					await ProxySettingLinux.UnsetProxy();
				}
				else if (Utils.IsMacOS())
				{
					await ProxySettingOSX.UnsetProxy();
				}
				break;
			case ESysProxyType.Pac:
				if (Utils.IsWindows())
				{
					await SetWindowsProxyPac(localPort);
				}
				break;
			}
			if (type != ESysProxyType.Pac && Utils.IsWindows())
			{
				_pacManager.Value.Stop();
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
		return true;
	}

	private static string SanitizeExceptions(Config config)
	{
		string systemProxyExceptions = config.SystemProxyItem.SystemProxyExceptions;
		if (systemProxyExceptions.IsNullOrEmpty())
		{
			return string.Empty;
		}
		IEnumerable<string> values = from item in systemProxyExceptions.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			select item.Replace(" ", string.Empty) into item
			where item.Length > 0
			select item;
		return string.Join(',', values);
	}

	private static (string strProxy, string strExceptions) GetWindowsProxyString(Config config, int port)
	{
		string text = config.SystemProxyItem.SystemProxyExceptions.Replace(" ", "");
		if (config.SystemProxyItem.NotProxyLocalAddress)
		{
			text = "<local>;" + text;
		}
		string empty = string.Empty;
		empty = ((!config.SystemProxyItem.SystemProxyAdvancedProtocol.IsNullOrEmpty()) ? config.SystemProxyItem.SystemProxyAdvancedProtocol.Replace("{ip}", "127.0.0.1").Replace("{http_port}", port.ToString()).Replace("{socks_port}", port.ToString()) : $"{"127.0.0.1"}:{port}");
		return (strProxy: empty, strExceptions: text);
	}

	[SupportedOSPlatform("windows")]
	private static async Task SetWindowsProxyPac(int port)
	{
		int portPac = AppManager.Instance.GetLocalPort(EInboundProtocol.pac);
		await _pacManager.Value.StartAsync(port, portPac);
		ProxySettingWindows.SetProxy($"{"http://"}{"127.0.0.1"}:{portPac}/pac?t={DateTime.Now.Ticks}", "", 4);
	}
}
