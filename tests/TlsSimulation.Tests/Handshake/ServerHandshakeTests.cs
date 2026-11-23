using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging.Abstractions;
using TlsSimulation.Crypto;
using TlsSimulation.Handshake;
using TlsSimulation.Nodes;
using TlsSimulation.Pki;
using TlsSimulation.Protocol;
using TlsSimulation.Setup;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.Handshake;

public sealed class ServerHandshakeTests
{
    private const string ClientId = "A";
    private const string ServerId = "B";
    private const string NotReady = "NotReady";
    private const string AlteredTag = "AlteredTag";

    [Theory]
    [InlineData(NotReady)]
    [InlineData(AlteredTag)]
    public async Task HandleClientFinished_WhenFinishedIsNotAuthenticReady_ThrowsHandshakeFailed(string scenario)
    {
        // Arrange
        await using var factory = new CertificateAuthorityFactory();
        using var httpClient = factory.CreateClient();
        var nodeFactory = new NodeFactory(new CertificateAuthorityClient(httpClient), NullLogger<NodeFactory>.Instance);
        using var serverNode = await nodeFactory.CreateAsync(ServerId, TestContext.Current.CancellationToken);
        var sut = new ServerHandshake(serverNode, ClientId, NullLogger.Instance);
        var clientHello = new ClientHello(RandomNumberGenerator.GetBytes(TlsConstants.RandomLength));
        var serverHello = sut.HandleClientHello(clientHello);
        var premaster = RandomNumberGenerator.GetBytes(TlsConstants.PremasterSecretLength);
        sut.HandleClientKeyExchange(new ClientKeyExchange(EncryptForServer(serverNode, premaster)));
        var clientSession = SecureSession.ForClient(ServerId, SessionKeys.Derive(premaster, clientHello.Random, serverHello.Random));
        var invalid = CreateInvalidFinished(scenario, clientSession);

        // Act
        var ex = Assert.Throws<TlsSimulationException>(() => sut.HandleClientFinished(invalid));

        // Assert
        Assert.Equal(SimulationFailure.HandshakeFailed, ex.Failure);
    }

    private static byte[] EncryptForServer(SimulatedNode serverNode, byte[] premaster)
    {
        using var certificate = X509Certificate2.CreateFromPem(serverNode.CertificatePem);
        using var publicKey = certificate.GetRSAPublicKey();

        return publicKey!.Encrypt(premaster, RSAEncryptionPadding.OaepSHA256);
    }

    private static Finished CreateInvalidFinished(string scenario, SecureSession clientSession)
    {
        switch (scenario)
        {
            case NotReady:
                return new Finished(clientSession.Protect("not ready"u8));
            case AlteredTag:
                var record = clientSession.Protect("ready"u8);
                byte[] tag = [.. record.Tag];
                tag[0] ^= 0x01;
                return new Finished(record with { Tag = tag });
            default:
                throw new ArgumentException($"Unknown scenario {scenario}", nameof(scenario));
        }
    }
}
