namespace ServiceLib.Tests.Manager;

public class OwnedLocalPortLeaseTests
{
    [Test]
    public async Task PreferredLease_StaysClaimedAcrossHandoffUntilDisposed()
    {
        using var first = OwnedLocalPortLease.ReservePreferred(0);
        var port = first.Port;
        first.ReleaseForHandoff();

        using var second = OwnedLocalPortLease.ReservePreferred(port);

        await second.Port.Should().NotBeEqualTo(port);
    }

    [Test]
    public async Task ExactLease_RejectsPortAlreadyClaimedByAnotherLease()
    {
        using var first = OwnedLocalPortLease.ReservePreferred(0);
        var port = first.Port;
        first.ReleaseForHandoff();

        var threw = false;
        try
        {
            using var _ = OwnedLocalPortLease.ReserveExact(port);
        }
        catch (IOException)
        {
            threw = true;
        }

        await threw.Should().BeTrue();
    }

    [Test]
    public async Task ActiveReservation_HoldsOperatingSystemPortUntilHandoff()
    {
        using var lease = OwnedLocalPortLease.ReservePreferred(0);
        var bindFailed = false;
        try
        {
            var listener = new TcpListener(IPAddress.Loopback, lease.Port);
            try
            {
                listener.Start();
            }
            finally
            {
                listener.Stop();
            }
        }
        catch (SocketException)
        {
            bindFailed = true;
        }

        await bindFailed.Should().BeTrue();
    }
}
