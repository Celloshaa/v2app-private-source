namespace ServiceLib.Manager;

internal static class Zapret2RelayNodeBuilder
{
    public static ProfileItem Build(ProfileItem source, int relayPort)
    {
        if (relayPort is <= 0 or >= 65536)
        {
            throw new ArgumentOutOfRangeException(nameof(relayPort));
        }

        var clone = JsonUtils.DeepCopy(source)
            ?? throw new InvalidOperationException("Could not clone the profile for the W2 relay.");
        var originalAddress = source.Address;
        var originalIsDomain = !originalAddress.IsNullOrEmpty() && !IPAddress.TryParse(originalAddress, out _);
        var transport = clone.GetTransportExtra();

        if (originalIsDomain)
        {
            if ((clone.StreamSecurity == Global.StreamSecurity || clone.StreamSecurity == Global.StreamSecurityReality)
                && clone.Sni.IsNullOrEmpty())
            {
                clone.Sni = originalAddress;
            }

            transport = clone.GetNetwork() switch
            {
                nameof(ETransport.ws) or nameof(ETransport.httpupgrade) or nameof(ETransport.xhttp)
                    when transport.Host.IsNullOrEmpty()
                    => transport with { Host = originalAddress },
                nameof(ETransport.grpc) when transport.GrpcAuthority.IsNullOrEmpty()
                    => transport with { GrpcAuthority = originalAddress },
                _ => transport
            };
        }

        clone.Address = Global.Loopback;
        clone.Port = relayPort;
        clone.SetTransportExtra(transport);
        return clone;
    }
}
