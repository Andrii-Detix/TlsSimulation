using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging.Abstractions;
using TlsSimulation.Nodes;
using TlsSimulation.Pki;
using TlsSimulation.Setup;
using TlsSimulation.Tests.Infrastructure;
using TlsSimulation.Tests.TestDoubles;

namespace TlsSimulation.Tests.Nodes;

public sealed class NodeFactoryTests
{
    private const string NodeId = "A";

    [Fact]
    public async Task CreateAsync_WhenCertificateAuthorityIsReachable_ReturnsNodeWithCertificateThatValidates()
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var httpClient = factory.CreateClient();
        var authority = new CertificateAuthorityClient(httpClient);
        var sut = new NodeFactory(authority, NullLogger<NodeFactory>.Instance);

        // Act
        using var actual = await sut.CreateAsync(NodeId, TestContext.Current.CancellationToken);
        using var certificate = X509Certificate2.CreateFromPem(actual.CertificatePem);
        var validation = await authority.ValidateAsync(actual.CertificatePem, NodeId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(NodeId, actual.Id);
        Assert.Equal($"CN={NodeId}", certificate.Subject);
        Assert.True(validation.IsValid);
    }

    [Fact]
    public async Task CreateAsync_WhenCertificateAuthorityCannotBeReached_ThrowsCertificateAuthorityUnavailable()
    {
        // Arrange
        using var httpClient = new HttpClient(new ThrowingHttpMessageHandler()) { BaseAddress = new Uri("http://ca.test/") };
        var sut = new NodeFactory(new CertificateAuthorityClient(httpClient), NullLogger<NodeFactory>.Instance);

        // Act
        var ex = await Assert.ThrowsAsync<TlsSimulationException>(() => sut.CreateAsync(NodeId, TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(SimulationFailure.CertificateAuthorityUnavailable, ex.Failure);
    }
}
