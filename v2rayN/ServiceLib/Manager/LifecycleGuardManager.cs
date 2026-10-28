namespace ServiceLib.Manager;

public sealed class LifecycleGuardManager
{
    private const string StateFileName = "v2app-lifetime-state.json";
    private static readonly Lazy<LifecycleGuardManager> LazyInstance = new(() => new LifecycleGuardManager());
    private bool _tunOwned;
    private bool _proxyOwned;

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
            var helper = GetHelperPath();
            if (!File.Exists(helper))
            {
                Logging.SaveLog("Lifecycle guard helper is missing.");
                return;
            }

            var statePath = GetStatePath();
            if (File.Exists(statePath))
            {
                RunHelper(helper, "cleanup", statePath);
            }

            _tunOwned = false;
            _proxyOwned = false;
            WriteState();

            var psi = new ProcessStartInfo
            {
                FileName = helper,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(helper)!
            };
            psi.ArgumentList.Add("watch");
            psi.ArgumentList.Add(statePath);

            using var process = Process.Start(psi);
            if (process is null)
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
            if (!File.Exists(GetStatePath()))
            {
                return;
            }

            _tunOwned = owned;
            WriteState();
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Lifecycle guard TUN state", ex);
        }
    }

    public void MarkProxyOwned(bool owned)
    {
        if (!Utils.IsWindows())
        {
            return;
        }

        try
        {
            if (!File.Exists(GetStatePath()))
            {
                return;
            }

            _proxyOwned = owned;
            WriteState();
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Lifecycle guard proxy state", ex);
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
            var statePath = GetStatePath();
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

    private void WriteState()
    {
        using var owner = Process.GetCurrentProcess();
        var state = new LifecycleGuardState
        {
            OwnerPid = Environment.ProcessId,
            OwnerStartTimeUtcTicks = owner.StartTime.ToUniversalTime().Ticks,
            ProxyPort = AppManager.Instance.GetLocalPort(EInboundProtocol.socks),
            PacPort = AppManager.Instance.GetLocalPort(EInboundProtocol.pac),
            AppBaseDirectory = AppContext.BaseDirectory,
            TunOwned = _tunOwned,
            ProxyOwned = _proxyOwned
        };

        var path = GetStatePath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, path, overwrite: true);
    }

    private static void RunHelper(string helper, string command, string statePath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = helper,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(helper)!
        };
        psi.ArgumentList.Add(command);
        psi.ArgumentList.Add(statePath);

        using var process = Process.Start(psi);
        process?.WaitForExit(5000);
    }

    private static string GetStatePath() => Utils.GetConfigPath(StateFileName);

    private static string GetHelperPath()
        => Path.Combine(Utils.GetBinPath(string.Empty), "lifecycle", "v2rayN.LifecycleHelper.exe");

    private sealed class LifecycleGuardState
    {
        public int OwnerPid { get; set; }
        public long OwnerStartTimeUtcTicks { get; set; }
        public int ProxyPort { get; set; }
        public int PacPort { get; set; }
        public string AppBaseDirectory { get; set; } = string.Empty;
        public bool TunOwned { get; set; }
        public bool ProxyOwned { get; set; }
    }
}
