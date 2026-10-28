namespace ServiceLib.Manager;

public sealed class LifecycleGuardManager
{
    private const string StateFileName = "v2app-lifetime-state.json";
    private static readonly Lazy<LifecycleGuardManager> LazyInstance = new(() => new LifecycleGuardManager());
    private bool _tunOwned;
    private bool _proxyOwned;
    private ProxySnapshot? _previousProxySnapshot;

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
            _previousProxySnapshot = null;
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

    public void BeginProxyOwnership()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            if (!File.Exists(GetStatePath()) || _proxyOwned)
            {
                return;
            }

            var snapshot = ServiceLib.Handler.SysProxy.ProxySettingWindows.CaptureSnapshot();
            _previousProxySnapshot = new ProxySnapshot(
                snapshot.ProxyEnable,
                snapshot.ProxyServer,
                snapshot.ProxyOverride,
                snapshot.AutoConfigUrl);
            // Record ownership intent before mutating WinINet so a crash between the two operations
            // can still restore the previous proxy if the candidate endpoint became current.
            _proxyOwned = true;
            WriteState();
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Lifecycle guard proxy capture", ex);
        }
    }

    public bool ReleaseProxyOwnership()
    {
        if (!OperatingSystem.IsWindows() || !_proxyOwned)
        {
            return false;
        }

        try
        {
            var currentWindows = ServiceLib.Handler.SysProxy.ProxySettingWindows.CaptureSnapshot();
            var current = new ProxySnapshot(
                currentWindows.ProxyEnable,
                currentWindows.ProxyServer,
                currentWindows.ProxyOverride,
                currentWindows.AutoConfigUrl);
            if (CurrentProxyMatchesOwnedEndpoint(current))
            {
                if (_previousProxySnapshot is not null)
                {
                    _ = ServiceLib.Handler.SysProxy.ProxySettingWindows.RestoreSnapshot(
                        new ServiceLib.Handler.SysProxy.ProxySettingWindows.ProxySnapshot(
                            _previousProxySnapshot.ProxyEnable,
                            _previousProxySnapshot.ProxyServer,
                            _previousProxySnapshot.ProxyOverride,
                            _previousProxySnapshot.AutoConfigUrl));
                }
                else
                {
                    _ = ServiceLib.Handler.SysProxy.ProxySettingWindows.UnsetProxy();
                }
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Lifecycle guard proxy restore", ex);
        }
        finally
        {
            _proxyOwned = false;
            _previousProxySnapshot = null;
            WriteState();
        }

        // Ownership was handled even when another actor had already replaced the current proxy;
        // in that case leaving the newer external state untouched is the correct release behavior.
        return true;
    }

    public void ClearProxyOwnership()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        _proxyOwned = false;
        _previousProxySnapshot = null;
        WriteState();
    }

    private static bool CurrentProxyMatchesOwnedEndpoint(ProxySnapshot snapshot)
    {
        var proxyPort = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
        var pacPort = AppManager.Instance.GetLocalPort(EInboundProtocol.pac);
        return ((snapshot.ProxyEnable ?? 0) != 0 && MentionsOwnedLoopback(snapshot.ProxyServer, proxyPort))
            || MentionsOwnedLoopback(snapshot.AutoConfigUrl, pacPort);
    }

    private static bool MentionsOwnedLoopback(string? value, int port)
    {
        if (port <= 0 || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }
        return value.Contains($"127.0.0.1:{port}", StringComparison.OrdinalIgnoreCase)
            || value.Contains($"localhost:{port}", StringComparison.OrdinalIgnoreCase);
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
            ProxyOwned = _proxyOwned,
            PreviousProxyCaptured = _previousProxySnapshot is not null,
            PreviousProxyEnable = _previousProxySnapshot?.ProxyEnable,
            PreviousProxyServer = _previousProxySnapshot?.ProxyServer,
            PreviousProxyOverride = _previousProxySnapshot?.ProxyOverride,
            PreviousAutoConfigUrl = _previousProxySnapshot?.AutoConfigUrl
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

    private sealed record ProxySnapshot(
        int? ProxyEnable,
        string? ProxyServer,
        string? ProxyOverride,
        string? AutoConfigUrl);

    private sealed class LifecycleGuardState
    {
        public int OwnerPid { get; set; }
        public long OwnerStartTimeUtcTicks { get; set; }
        public int ProxyPort { get; set; }
        public int PacPort { get; set; }
        public string AppBaseDirectory { get; set; } = string.Empty;
        public bool TunOwned { get; set; }
        public bool ProxyOwned { get; set; }
        public bool PreviousProxyCaptured { get; set; }
        public int? PreviousProxyEnable { get; set; }
        public string? PreviousProxyServer { get; set; }
        public string? PreviousProxyOverride { get; set; }
        public string? PreviousAutoConfigUrl { get; set; }
    }
}
