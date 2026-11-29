using System.Net;
using System.Security.Cryptography.X509Certificates;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.CertificateAuthority.Authority;

public sealed class RootCertificateEndpointTests
{
    [Fact]
    public async Task GetRootCertificate_WhenRequested_ReturnsSelfSignedCaCertificate()
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var client = factory.CreateClient();
        using var chain = new X509Chain();

        // Act
        using var response = await client.GetAsync("/root-certificate", TestContext.Current.CancellationToken);
        var pem = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var actual = X509Certificate2.CreateFromPem(pem);
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(actual);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = factory.Clock.GetUtcNow().UtcDateTime;
        var chainBuilt = chain.Build(actual);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("CN=TlsSimulation Root CA", actual.Subject);
        Assert.Equal(actual.Subject, actual.Issuer);
        Assert.True(chainBuilt);
        Assert.True(actual.Extensions.OfType<X509BasicConstraintsExtension>().Single().CertificateAuthority);
    }
}
