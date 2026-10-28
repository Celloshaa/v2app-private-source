namespace ServiceLib.Manager;

/// <summary>
/// W2-owned TCP relay that reserves the outbound source ports before any WinDivert filter starts.
/// Each accepted local connection consumes exactly one reserved outbound socket, so a Zapret2
/// test filter can identify only the flows owned by that test session.
/// </summary>
internal sealed class Zapret2FlowRelay : IAsyncDisposable
{
    private readonly TcpListener _listener;
    private readonly IPAddress _remoteAddress;
    private readonly int _remotePort;
    private readonly ConcurrentQueue<Socket> _reservedOutbound;
    private readonly CancellationTokenSource _cts = new();
    private readonly ConcurrentBag<Task> _connections = [];
    private Task? _acceptLoop;
    private int _started;

    private Zapret2FlowRelay(
        TcpListener listener,
        IPAddress remoteAddress,
        int remotePort,
        IEnumerable<Socket> reservedOutbound)
    {
        _listener = listener;
        _remoteAddress = remoteAddress;
        _remotePort = remotePort;
        _reservedOutbound = new ConcurrentQueue<Socket>(reservedOutbound);
        SourcePorts = _reservedOutbound
            .Select(socket => ((IPEndPoint)socket.LocalEndPoint!).Port)
            .Order()
            .ToArray();
        ListenPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
    }

    public int ListenPort { get; }
    public IReadOnlyList<int> SourcePorts { get; }
    public IPAddress RemoteAddress => _remoteAddress;
    public int RemotePort => _remotePort;

    public static Zapret2FlowRelay Reserve(IPAddress remoteAddress, int remotePort, int connectionCapacity)
    {
        ArgumentNullException.ThrowIfNull(remoteAddress);
        if (remotePort is <= 0 or >= 65536)
        {
            throw new ArgumentOutOfRangeException(nameof(remotePort));
        }
        if (connectionCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(connectionCapacity));
        }

        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var reserved = new List<Socket>(connectionCapacity);
        try
        {
            for (var i = 0; i < connectionCapacity; i++)
            {
                var socket = new Socket(remoteAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                socket.NoDelay = true;
                var localAddress = remoteAddress.AddressFamily == AddressFamily.InterNetwork
                    ? IPAddress.Any
                    : IPAddress.IPv6Any;
                socket.Bind(new IPEndPoint(localAddress, 0));
                reserved.Add(socket);
            }

            return new Zapret2FlowRelay(listener, remoteAddress, remotePort, reserved);
        }
        catch
        {
            foreach (var socket in reserved)
            {
                socket.Dispose();
            }
            listener.Stop();
            throw;
        }
    }

    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) != 0)
        {
            return;
        }
        _acceptLoop = AcceptLoopAsync(_cts.Token);
    }

    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var inbound = await _listener.AcceptTcpClientAsync(cancellationToken);
                if (!_reservedOutbound.TryDequeue(out var outbound))
                {
                    inbound.Dispose();
                    continue;
                }

                var task = ForwardAsync(inbound, outbound, cancellationToken);
                _connections.Add(task);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task ForwardAsync(TcpClient inbound, Socket outbound, CancellationToken cancellationToken)
    {
        using (inbound)
        using (outbound)
        {
            await outbound.ConnectAsync(new IPEndPoint(_remoteAddress, _remotePort), cancellationToken);
            using var outboundStream = new NetworkStream(outbound, ownsSocket: false);
            var inboundStream = inbound.GetStream();

            var upstream = PumpAsync(inboundStream, outboundStream, cancellationToken);
            var downstream = PumpAsync(outboundStream, inboundStream, cancellationToken);
            await Task.WhenAny(upstream, downstream);

            TryShutdown(inbound.Client);
            TryShutdown(outbound);
            await IgnoreTerminalAsync(upstream);
            await IgnoreTerminalAsync(downstream);
        }
    }

    private static async Task PumpAsync(Stream source, Stream destination, CancellationToken cancellationToken)
    {
        await source.CopyToAsync(destination, 81920, cancellationToken);
        await destination.FlushAsync(cancellationToken);
    }

    private static async Task IgnoreTerminalAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
        {
        }
    }

    private static void TryShutdown(Socket socket)
    {
        try
        {
            socket.Shutdown(SocketShutdown.Both);
        }
        catch
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _listener.Stop();
        while (_reservedOutbound.TryDequeue(out var socket))
        {
            socket.Dispose();
        }

        if (_acceptLoop is not null)
        {
            await IgnoreTerminalAsync(_acceptLoop);
        }
        await Task.WhenAll(_connections.Select(IgnoreTerminalAsync));
        _cts.Dispose();
    }
}
