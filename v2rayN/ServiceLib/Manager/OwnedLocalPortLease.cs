namespace ServiceLib.Manager;

internal sealed class OwnedLocalPortLease : IDisposable
{
    private static readonly object Sync = new();
    private static readonly HashSet<int> ClaimedPorts = [];

    private TcpListener? _listener;
    private int _disposed;

    private OwnedLocalPortLease(TcpListener listener, int port)
    {
        _listener = listener;
        Port = port;
    }

    public int Port { get; }

    public static OwnedLocalPortLease ReservePreferred(int preferredPort)
    {
        lock (Sync)
        {
            if (preferredPort is > 0 and < 65536
                && !ClaimedPorts.Contains(preferredPort)
                && TryBind(preferredPort, out var preferred))
            {
                ClaimedPorts.Add(preferredPort);
                return new OwnedLocalPortLease(preferred!, preferredPort);
            }

            while (true)
            {
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                var port = ((IPEndPoint)listener.LocalEndpoint).Port;
                if (ClaimedPorts.Add(port))
                {
                    return new OwnedLocalPortLease(listener, port);
                }
                listener.Stop();
            }
        }
    }

    public static OwnedLocalPortLease ReserveExact(int port)
    {
        if (port is <= 0 or >= 65536)
        {
            throw new ArgumentOutOfRangeException(nameof(port));
        }

        lock (Sync)
        {
            if (ClaimedPorts.Contains(port) || !TryBind(port, out var listener))
            {
                throw new IOException($"Local port {port} is already in use.");
            }
            ClaimedPorts.Add(port);
            return new OwnedLocalPortLease(listener!, port);
        }
    }

    public void ReleaseForHandoff()
    {
        var listener = Interlocked.Exchange(ref _listener, null);
        listener?.Stop();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        ReleaseForHandoff();
        lock (Sync)
        {
            ClaimedPorts.Remove(Port);
        }
    }

    private static bool TryBind(int port, out TcpListener? listener)
    {
        listener = new TcpListener(IPAddress.Loopback, port);
        try
        {
            listener.Start();
            return true;
        }
        catch (SocketException)
        {
            listener.Stop();
            listener = null;
            return false;
        }
    }
}
