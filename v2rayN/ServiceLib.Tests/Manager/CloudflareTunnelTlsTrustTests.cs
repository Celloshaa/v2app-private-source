using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace ServiceLib.Tests.Manager;

public class CloudflareTunnelTlsTrustTests
{
    [Test]
    public async Task OfficialCloudflareOriginRoots_AreBundledForEdgeTrust()
    {
        await CloudflareTunnelTlsTrust.TrustedRootCount.Should().BeEqualTo(2);
        await CloudflareTunnelTlsTrust.Http2ServerName.Should().BeEqualTo("h2.cftunnel.com");
    }

    [Test]
    public async Task ForgedCloudflareLookingSelfSignedCertificate_IsRejected()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=CloudFlare Origin Certificate",
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(1));

        var accepted = CloudflareTunnelTlsTrust.Validate(
            certificate,
            null,
            SslPolicyErrors.RemoteCertificateChainErrors);

        await accepted.Should().BeFalse();
    }

    [Test]
    public async Task NameMismatch_IsNeverWaivedEvenWhenOnlyOtherErrorIsChainTrust()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=h2.cftunnel.com", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(1));

        var accepted = CloudflareTunnelTlsTrust.Validate(
            certificate,
            null,
            SslPolicyErrors.RemoteCertificateNameMismatch | SslPolicyErrors.RemoteCertificateChainErrors);

        await accepted.Should().BeFalse();
    }
}
