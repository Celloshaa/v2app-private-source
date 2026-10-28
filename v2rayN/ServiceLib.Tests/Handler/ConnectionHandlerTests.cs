using System.Net;

namespace ServiceLib.Tests.Handler;

public class ConnectionHandlerTests
{
    [Test]
    public async Task Generate204_RequiresExact204AndRejectsBlockOrRedirectStatuses()
    {
        const string url = "https://www.google.com/generate_204";

        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.NoContent).Should().BeTrue();
        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.OK).Should().BeFalse();
        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.Forbidden).Should().BeFalse();
        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.UnavailableForLegalReasons).Should().BeFalse();
        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.InternalServerError).Should().BeFalse();
        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.Redirect).Should().BeFalse();
    }

    [Test]
    public async Task NonGenerate204PingTarget_Requires2xx()
    {
        const string url = "https://www.apple.com/library/test/success.html";

        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.OK).Should().BeTrue();
        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.NoContent).Should().BeTrue();
        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.Redirect).Should().BeFalse();
        await ConnectionHandler.IsExpectedPingResponse(url, HttpStatusCode.Forbidden).Should().BeFalse();
    }
}
