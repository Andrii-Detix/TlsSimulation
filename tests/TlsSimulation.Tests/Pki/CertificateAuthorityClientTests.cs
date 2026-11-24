using TlsSimulation.Pki;
using TlsSimulation.Setup;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.Pki;

public sealed class CertificateAuthorityClientTests
{
    [Fact]
    public async Task ValidateAsync_WhenCertificateAuthorityRejectsRequest_ThrowsProtocolViolation()
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var httpClient = factory.CreateClient();
        var sut = new CertificateAuthorityClient(httpClient);

        // Act
        var ex = await Assert.ThrowsAsync<TlsSimulationException>(
            () => sut.ValidateAsync(string.Empty, "A", TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(SimulationFailure.ProtocolViolation, ex.Failure);
    }
}
