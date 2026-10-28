using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using ServiceLib.Common;
using ServiceLib.Enums;

namespace ServiceLib.Manager;

public sealed class LifecycleGuardManager
{
	private sealed class LifecycleGuardState
	{
		public int OwnerPid { get; set; }

		public long OwnerStartTimeUtcTicks { get; set; }

		public int ProxyPort { get; set; }

		public int PacPort { get; set; }

		public string AppBaseDirectory { get; set; } = string.Empty;

		public bool TunOwned { get; set; }
	}

	private const string StateFileName = "v2app-lifetime-state.json";

	private static readonly Lazy<LifecycleGuardManager> LazyInstance = new Lazy<LifecycleGuardManager>(() => new LifecycleGuardManager());

	public static LifecycleGuardManager Instance => LazyInstance.Value;

	private LifecycleGuardManager()
	{
	}

	public void Start()
	{
		if (!Utils.IsWindows())
		{
			return;
		}
		try
		{
			string helperPath = GetHelperPath();
			if (!File.Exists(helperPath))
			{
				Logging.SaveLog("Lifecycle guard helper is missing.");
				return;
			}
			string statePath = GetStatePath();
			if (File.Exists(statePath))
			{
				RunHelper(helperPath, "cleanup", statePath);
			}
			WriteState(tunOwned: false);
			using Process process = Process.Start(new ProcessStartInfo
			{
				FileName = helperPath,
				UseShellExecute = false,
				CreateNoWindow = true,
				WorkingDirectory = Path.GetDirectoryName(helperPath),
				ArgumentList = { "watch", statePath }
			});
			if (process == null)
			{
				Logging.SaveLog("Lifecycle guard did not start.");
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Lifecycle guard start", ex);
		}
	}

	public void MarkTunOwned(bool owned)
	{
		if (!Utils.IsWindows())
		{
			return;
		}
		try
		{
			if (File.Exists(GetStatePath()))
			{
				WriteState(owned);
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Lifecycle guard TUN state", ex);
		}
	}

	public void CompleteNormalShutdown()
	{
		if (!Utils.IsWindows())
		{
			return;
		}
		try
		{
			string statePath = GetStatePath();
			if (File.Exists(statePath))
			{
				File.Delete(statePath);
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Lifecycle guard shutdown", ex);
		}
	}

	private static void WriteState(bool tunOwned)
	{
		using Process process = Process.GetCurrentProcess();
		LifecycleGuardState value = new LifecycleGuardState
		{
			OwnerPid = Environment.ProcessId,
			OwnerStartTimeUtcTicks = process.StartTime.ToUniversalTime().Ticks,
			ProxyPort = AppManager.Instance.GetLocalPort(EInboundProtocol.socks),
			PacPort = AppManager.Instance.GetLocalPort(EInboundProtocol.pac),
			AppBaseDirectory = AppContext.BaseDirectory,
			TunOwned = tunOwned
		};
		string statePath = GetStatePath();
		Directory.CreateDirectory(Path.GetDirectoryName(statePath));
		string text = statePath + ".tmp";
		File.WriteAllText(text, JsonSerializer.Serialize(value, new JsonSerializerOptions
		{
			WriteIndented = true
		}));
		File.Move(text, statePath, overwrite: true);
	}

	private static void RunHelper(string helper, string command, string statePath)
	{
		using Process process = Process.Start(new ProcessStartInfo
		{
			FileName = helper,
			UseShellExecute = false,
			CreateNoWindow = true,
			WorkingDirectory = Path.GetDirectoryName(helper),
			ArgumentList = { command, statePath }
		});
		process?.WaitForExit(5000);
	}

	private static string GetStatePath()
	{
		return Utils.GetConfigPath("v2app-lifetime-state.json");
	}

	private static string GetHelperPath()
	{
		return Path.Combine(Utils.GetBinPath(string.Empty), "lifecycle", "v2rayN.LifecycleHelper.exe");
	}
}
