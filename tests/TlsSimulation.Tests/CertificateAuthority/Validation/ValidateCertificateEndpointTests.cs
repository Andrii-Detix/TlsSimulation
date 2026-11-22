using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using TlsSimulation.CertificateAuthority.Contracts;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.CertificateAuthority.Validation;

public sealed class ValidateCertificateEndpointTests
{
    private const string NodeId = "A";

    [Fact]
    public async Task PostValidate_WhenCertificateIsIssuedForExpectedNode_ReturnsValidWithSubject()
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var client = factory.CreateClient();
        var certificatePem = await IssueAsync(client, NodeId);
        var expectedNotAfter = new DateTimeOffset(2000, 1, 31, 0, 0, 0, TimeSpan.Zero);

        // Act
        using var response = await client.PostAsJsonAsync("/certificates/validate", new ValidateCertificateRequest(certificatePem, NodeId), TestContext.Current.CancellationToken);
        var actual = await response.Content.ReadFromJsonAsync<ValidateCertificateResponse>(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(actual!.IsValid);
        Assert.Null(actual.Reason);
        Assert.Equal("CN=A", actual.Subject);
        Assert.Equal(expectedNotAfter, actual.NotAfter);
    }

    [Theory]
    [InlineData("SubjectMismatch", ValidationReasons.SubjectMismatch)]
    [InlineData("SelfSigned", ValidationReasons.UntrustedIssuer)]
    [InlineData("OtherRoot", ValidationReasons.UntrustedIssuer)]
    [InlineData("Malformed", ValidationReasons.Malformed)]
    [InlineData("Expired", ValidationReasons.Expired)]
    [InlineData("NotYetValid", ValidationReasons.NotYetValid)]
    public async Task PostValidate_WhenCertificateIsNotAcceptable_ReturnsInvalidWithReason(string scenario, string expectedReason)
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var client = factory.CreateClient();
        var request = await CreateRequestAsync(scenario, factory, client);

        // Act
        using var response = await client.PostAsJsonAsync("/certificates/validate", request, TestContext.Current.CancellationToken);
        var actual = await response.Content.ReadFromJsonAsync<ValidateCertificateResponse>(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(actual!.IsValid);
        Assert.Equal(expectedReason, actual.Reason);
        Assert.Null(actual.Subject);
        Assert.Null(actual.NotAfter);
    }

    [Fact]
    public async Task PostValidate_WhenRequiredFieldIsMissing_ReturnsBadRequest()
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var client = factory.CreateClient();

        // Act
        using var actual = await client.PostAsJsonAsync("/certificates/validate", new { CertificatePem = "not a certificate" }, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, actual.StatusCode);
    }

    private static async Task<ValidateCertificateRequest> CreateRequestAsync(string scenario, CertificateAuthorityFactory factory, HttpClient client)
    {
        switch (scenario)
        {
            case "SubjectMismatch":
                return new ValidateCertificateRequest(await IssueAsync(client, "F"), "E");
            case "SelfSigned":
                return new ValidateCertificateRequest(CreateSelfSignedPem(factory.Clock.GetUtcNow()), NodeId);
            case "OtherRoot":
                return new ValidateCertificateRequest(await IssueFromOtherAuthorityAsync(TimeSpan.Zero), NodeId);
            case "Malformed":
                return new ValidateCertificateRequest("not a certificate", NodeId);
            case "Expired":
                var expiring = await IssueAsync(client, NodeId);
                factory.Clock.Advance(TimeSpan.FromDays(31));
                return new ValidateCertificateRequest(expiring, NodeId);
            case "NotYetValid":
                return new ValidateCertificateRequest(await IssueFromOtherAuthorityAsync(TimeSpan.FromDays(1)), NodeId);
            default:
                throw new ArgumentException($"Unknown scenario {scenario}.", nameof(scenario));
        }
    }

    private static async Task<string> IssueFromOtherAuthorityAsync(TimeSpan advanceBeforeIssue)
    {
        await using var other = new CertificateAuthorityFactory();
        other.Clock.Advance(advanceBeforeIssue);
        using var otherClient = other.CreateClient();
        return await IssueAsync(otherClient, NodeId);
    }

    private static async Task<string> IssueAsync(HttpClient client, string nodeId)
    {
        using var key = RSA.Create(2048);
        var csrPem = new CertificateRequest($"CN={nodeId}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1).CreateSigningRequestPem();
        using var response = await client.PostAsJsonAsync("/certificates", new IssueCertificateRequest(nodeId, csrPem), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<IssueCertificateResponse>(TestContext.Current.CancellationToken);
        return body!.CertificatePem;
    }

    private static string CreateSelfSignedPem(DateTimeOffset now)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest($"CN={NodeId}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        return certificate.ExportCertificatePem();
    }
}
