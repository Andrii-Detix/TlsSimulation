using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using TlsSimulation.CertificateAuthority.Contracts;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.CertificateAuthority.Issuance;

public sealed class IssueCertificateEndpointTests
{
    private const string NodeId = "A";

    [Fact]
    public async Task PostCertificates_WhenCsrIsValid_ReturnsLeafCertificateSignedByRoot()
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        factory.Clock.Advance(TimeSpan.FromMilliseconds(1500));
        using var client = factory.CreateClient();
        using var key = RSA.Create(2048);
        var csrPem = CreateCsrPem(key, $"CN={NodeId}");
        var expectedNotBefore = new DateTime(2000, 1, 1, 0, 0, 1, DateTimeKind.Utc);
        using var chain = new X509Chain();

        // Act
        using var response = await client.PostAsJsonAsync("/certificates", new IssueCertificateRequest(NodeId, csrPem), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<IssueCertificateResponse>(TestContext.Current.CancellationToken);
        using var actual = X509Certificate2.CreateFromPem(body!.CertificatePem);
        var rootPem = await client.GetStringAsync("/root-certificate", TestContext.Current.CancellationToken);
        using var root = X509Certificate2.CreateFromPem(rootPem);
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(root);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = factory.Clock.GetUtcNow().UtcDateTime;
        var chainBuilt = chain.Build(actual);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"CN={NodeId}", actual.Subject);
        Assert.Equal(root.Subject, actual.Issuer);
        Assert.True(chainBuilt);
        Assert.False(actual.Extensions.OfType<X509BasicConstraintsExtension>().Single().CertificateAuthority);
        Assert.True(actual.Extensions.OfType<X509KeyUsageExtension>().Single().KeyUsages.HasFlag(X509KeyUsageFlags.KeyEncipherment));
        Assert.Equal(expectedNotBefore, actual.NotBefore.ToUniversalTime());
        Assert.Equal(expectedNotBefore.AddDays(30), actual.NotAfter.ToUniversalTime());
        Assert.False(actual.HasPrivateKey);
    }

    [Theory]
    [InlineData("SubjectMismatch")]
    [InlineData("MalformedCsr")]
    [InlineData("InvalidSignature")]
    [InlineData("MissingNodeId")]
    [InlineData("MissingCsrPem")]
    public async Task PostCertificates_WhenRequestIsInvalid_ReturnsBadRequestProblem(string scenario)
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var client = factory.CreateClient();
        using var key = RSA.Create(2048);
        var body = CreateBody(scenario, key);

        // Act
        using var response = await client.PostAsJsonAsync("/certificates", body, TestContext.Current.CancellationToken);
        var actual = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(400, actual.GetProperty("status").GetInt32());
    }

    private static object CreateBody(string scenario, RSA key)
    {
        return scenario switch
        {
            "SubjectMismatch" => new IssueCertificateRequest(NodeId, CreateCsrPem(key, "CN=B")),
            "MalformedCsr" => new IssueCertificateRequest(NodeId, "not a certificate signing request"),
            "InvalidSignature" => new IssueCertificateRequest(NodeId, CreateCsrPemWithAlteredSignature(key)),
            "MissingNodeId" => new { CsrPem = CreateCsrPem(key, $"CN={NodeId}") },
            "MissingCsrPem" => new { NodeId },
            _ => throw new ArgumentException($"Unknown scenario {scenario}.", nameof(scenario)),
        };
    }

    private static string CreateCsrPem(RSA key, string subject)
    {
        return new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1).CreateSigningRequestPem();
    }

    private static string CreateCsrPemWithAlteredSignature(RSA key)
    {
        var request = new CertificateRequest($"CN={NodeId}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var der = request.CreateSigningRequest();
        der[^1] ^= 0xFF;
        return PemEncoding.WriteString("CERTIFICATE REQUEST", der);
    }
}
