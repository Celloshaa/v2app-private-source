using ServiceLib.Tests.CoreConfig;

namespace ServiceLib.Tests.Manager;

public class AppManagerPortTests
{
    [Test]
    public async Task GetLocalPort_WhenSocksInboundMissing_UsesV2AppDefault10809()
    {
        var config = CoreConfigTestFactory.CreateConfig();
        config.Inbound = [];
        CoreConfigTestFactory.BindAppManagerConfig(config);

        await Global.DefaultSocksPort.Should().BeEqualTo(10809);
        await AppManager.Instance.GetLocalPort(EInboundProtocol.socks).Should().BeEqualTo(Global.DefaultSocksPort);
    }
}
