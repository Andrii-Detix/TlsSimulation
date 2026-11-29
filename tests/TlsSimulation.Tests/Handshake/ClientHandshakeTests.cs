using System.Security.Cryptography;
using Microsoft.Extensions.Logging.Abstractions;
using TlsSimulation.Crypto;
using TlsSimulation.Handshake;
using TlsSimulation.Nodes;
using TlsSimulation.Pki;
using TlsSimulation.Protocol;
using TlsSimulation.Setup;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.Handshake;

public sealed class ClientHandshakeTests
{
    private const string ClientId = "A";
    private const string ServerId = "B";
    private const string NotReady = "NotReady";
    private const string AlteredTag = "AlteredTag";

    [Theory]
    [InlineData(NotReady)]
    [InlineData(AlteredTag)]
    public async Task HandleServerFinished_WhenFinishedIsNotAuthenticReady_ThrowsHandshakeFailed(string scenario)
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var httpClient = factory.CreateClient();
        var authority = new CertificateAuthorityClient(httpClient);
        var nodeFactory = new NodeFactory(authority, NullLogger<NodeFactory>.Instance);
        using var clientNode = await nodeFactory.CreateAsync(ClientId, TestContext.Current.CancellationToken);
        using var serverNode = await nodeFactory.CreateAsync(ServerId, TestContext.Current.CancellationToken);
        var sut = new ClientHandshake(clientNode, ServerId, authority, NullLogger.Instance);
        var clientHello = sut.CreateClientHello();
        var serverHello = new ServerHello(RandomNumberGenerator.GetBytes(TlsConstants.RandomLength), serverNode.CertificatePem);
        var keyExchange = await sut.HandleServerHelloAsync(serverHello, TestContext.Current.CancellationToken);
        var premaster = serverNode.DecryptPremaster(keyExchange.EncryptedPremaster);
        var serverSession = SecureSession.ForServer(ClientId, SessionKeys.Derive(premaster, clientHello.Random, serverHello.Random));
        var invalid = CreateInvalidFinished(scenario, serverSession);

        // Act
        var ex = Assert.Throws<TlsSimulationException>(() => sut.HandleServerFinished(invalid));

        // Assert
        Assert.Equal(SimulationFailure.HandshakeFailed, ex.Failure);
    }

    private static Finished CreateInvalidFinished(string scenario, SecureSession serverSession)
    {
        switch (scenario)
        {
            case NotReady:
                return new Finished(serverSession.Protect("not ready"u8));
            case AlteredTag:
                var record = serverSession.Protect("ready"u8);
                byte[] tag = [.. record.Tag];
                tag[0] ^= 0x01;
                return new Finished(record with { Tag = tag });
            default:
                throw new ArgumentException($"Unknown scenario {scenario}", nameof(scenario));
        }
    }
}
