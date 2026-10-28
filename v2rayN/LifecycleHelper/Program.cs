using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace v2rayN.LifecycleHelper;

internal static class Program
{
    private const string InternetSettings = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
    private const int InternetOptionSettingsChanged = 39;
    private const int InternetOptionRefresh = 37;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 2 || args[0] is not ("watch" or "cleanup"))
            {
                return 2;
            }

            var statePath = Path.GetFullPath(args[1]);
            return args[0] == "cleanup"
                ? CleanupFromState(statePath)
                : Watch(statePath);
        }
        catch
        {
            return 1;
        }
    }

    private static int Watch(string statePath)
    {
        var initial = ReadState(statePath);
        if (initial is null || initial.OwnerPid <= 0 || initial.OwnerStartTimeUtcTicks <= 0)
        {
            return 2;
        }

        while (File.Exists(statePath))
        {
            if (!OwnerStillMatches(initial.OwnerPid, initial.OwnerStartTimeUtcTicks))
            {
                return CleanupFromState(statePath);
            }

            Thread.Sleep(500);
        }

        return 0;
    }

    private static int CleanupFromState(string statePath)
    {
        var state = ReadState(statePath);
        if (state is null)
        {
            return 0;
        }

        ClearOwnedProxy(state);
        if (state.TunOwned)
        {
            RemoveOwnedTunConservatively(state);
        }

        TryDelete(statePath);
        return 0;
    }

    private static GuardState? ReadState(string statePath)
    {
        try
        {
            return File.Exists(statePath)
                ? JsonSerializer.Deserialize<GuardState>(File.ReadAllText(statePath), JsonOptions)
                : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool OwnerStillMatches(int pid, long startTimeUtcTicks)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited
                && process.StartTime.ToUniversalTime().Ticks == startTimeUtcTicks;
        }
        catch
        {
            return false;
        }
    }

    private static void ClearOwnedProxy(GuardState state)
    {
        try
        {
            // Only undo proxy state that this exact app instance deliberately owned.
            // A different portable V2App may legitimately use the same loopback port, so
            // an external core is a hard boundary: prefer leaving proxy state untouched
            // over breaking another live connection during crash cleanup.
            if (!state.ProxyOwned || HasExternalCoreProcess(state.AppBaseDirectory))
            {
                return;
            }

            using var key = Registry.CurrentUser.OpenSubKey(InternetSettings, writable: true);
            if (key is null)
            {
                return;
            }

            var proxyServer = key.GetValue("ProxyServer")?.ToString() ?? string.Empty;
            var autoConfigUrl = key.GetValue("AutoConfigURL")?.ToString() ?? string.Empty;
            var ownsNamedProxy = MentionsOwnedLoopback(proxyServer, state.ProxyPort);
            var ownsPac = MentionsOwnedLoopback(autoConfigUrl, state.PacPort);

            if (!ownsNamedProxy && !ownsPac)
            {
                return;
            }

            if (ownsNamedProxy)
            {
                key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
                key.SetValue("ProxyServer", string.Empty, RegistryValueKind.String);
                key.SetValue("ProxyOverride", string.Empty, RegistryValueKind.String);
            }

            if (ownsPac)
            {
                key.SetValue("AutoConfigURL", string.Empty, RegistryValueKind.String);
            }

            InternetSetOption(nint.Zero, InternetOptionSettingsChanged, nint.Zero, 0);
            InternetSetOption(nint.Zero, InternetOptionRefresh, nint.Zero, 0);
        }
        catch
        {
        }
    }

    private static bool MentionsOwnedLoopback(string value, int port)
    {
        if (port <= 0 || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Contains($"127.0.0.1:{port}", StringComparison.OrdinalIgnoreCase)
            || value.Contains($"localhost:{port}", StringComparison.OrdinalIgnoreCase);
    }

    private static void RemoveOwnedTunConservatively(GuardState state)
    {
        try
        {
            if (HasExternalCoreProcess(state.AppBaseDirectory))
            {
                return;
            }

            foreach (var tunName in new[] { "wintunsingbox_tun", "xray_tun" })
            {
                var hash = MD5.HashData(Encoding.UTF8.GetBytes(tunName));
                var guid = new Guid(hash);
                var psi = new ProcessStartInfo
                {
                    FileName = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                        "System32",
                        "pnputil.exe"),
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("/remove-device");
                psi.ArgumentList.Add($@"SWD\Wintun\{{{guid}}}");

                using var process = Process.Start(psi);
                process?.WaitForExit(5000);
            }
        }
        catch
        {
        }
    }

    private static bool HasExternalCoreProcess(string appBaseDirectory)
    {
        var normalizedBase = NormalizePath(appBaseDirectory);
        foreach (var name in new[] { "xray", "sing-box", "sing_box" })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        var executable = NormalizePath(process.MainModule?.FileName ?? string.Empty);
                        if (!string.IsNullOrEmpty(executable)
                            && !executable.StartsWith(normalizedBase, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                    catch
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static string NormalizePath(string value)
    {
        try
        {
            var full = Path.GetFullPath(value);
            return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
        }
        catch
        {
            return value;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }

    [DllImport("wininet.dll", SetLastError = true)]
    private static extern bool InternetSetOption(nint hInternet, int dwOption, nint lpBuffer, int dwBufferLength);

    private sealed class GuardState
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
