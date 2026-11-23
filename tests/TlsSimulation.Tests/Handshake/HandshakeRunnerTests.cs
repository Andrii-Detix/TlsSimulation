using System.Security.Cryptography;
using TlsSimulation.Crypto;
using TlsSimulation.Nodes;
using TlsSimulation.Pki;
using TlsSimulation.Setup;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.Handshake;

public sealed class HandshakeRunnerTests
{
    private const string WrongKey = "WrongKey";
    private const string OtherNode = "OtherNode";
    private const string SelfSigned = "SelfSigned";

    private static readonly string[] Nodes = ["A", "B", "C", "D", "E", "F"];
    private static readonly string[] Links = ["A-B", "B-C", "C-D", "D-E", "B-F", "F-E"];

    [Fact]
    public async Task EstablishAsync_WhenNodesAreNeighbours_StoresInteroperableSessionsInBothNodes()
    {
        // Arrange
        using var testEnvironment = await TestEnvironment.CreateAsync(Nodes, Links, TestContext.Current.CancellationToken);
        var sut = testEnvironment.Environment.Handshakes;
        var client = testEnvironment.Environment.Node("A");
        var server = testEnvironment.Environment.Node("B");

        // Act
        await sut.EstablishAsync(client, server, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(client.TryGetSession("B", out var clientSession));
        Assert.True(server.TryGetSession("A", out var serverSession));
        Assert.Equal("ping"u8.ToArray(), serverSession.Unprotect(clientSession.Protect("ping"u8)));
        Assert.Equal("pong"u8.ToArray(), clientSession.Unprotect(serverSession.Protect("pong"u8)));
    }

    [Fact]
    public async Task EstablishAsync_WhenNodesAreNotNeighbours_StoresSessionsOverMultiHopRoute()
    {
        // Arrange
        using var testEnvironment = await TestEnvironment.CreateAsync(Nodes, Links, TestContext.Current.CancellationToken);
        var sut = testEnvironment.Environment.Handshakes;
        var client = testEnvironment.Environment.Node("A");
        var server = testEnvironment.Environment.Node("E");

        // Act
        await sut.EstablishAsync(client, server, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["A", "B", "F", "E"], testEnvironment.Environment.Topology.FindShortestPath("A", "E"));
        Assert.True(client.TryGetSession("E", out _));
        Assert.True(server.TryGetSession("A", out _));
    }

    [Theory]
    [InlineData(WrongKey, SimulationFailure.HandshakeFailed, "could not be decrypted")]
    [InlineData(OtherNode, SimulationFailure.CertificateRejected, "SubjectMismatch")]
    [InlineData(SelfSigned, SimulationFailure.CertificateRejected, "UntrustedIssuer")]
    public async Task EstablishAsync_WhenResponderIsNotTheExpectedServer_ThrowsAndStoresNoSession(
        string scenario,
        SimulationFailure expectedFailure,
        string expectedMessagePart)
    {
        // Arrange
        using var testEnvironment = await TestEnvironment.CreateAsync(Nodes, Links, TestContext.Current.CancellationToken);
        using var responderKey = RSA.Create(TlsConstants.RsaKeySize);
        var sut = testEnvironment.Environment.Handshakes;
        var client = testEnvironment.Environment.Node("A");
        var responder = CreateResponder(scenario, testEnvironment.Environment, responderKey);

        // Act
        var ex = await Assert.ThrowsAsync<TlsSimulationException>(
            () => sut.EstablishAsync(client, responder, "E", TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(expectedFailure, ex.Failure);
        Assert.Contains(expectedMessagePart, ex.Message);
        Assert.False(client.TryGetSession("E", out _));
        Assert.False(responder.TryGetSession("A", out _));
    }

    private static SimulatedNode CreateResponder(string scenario, SimulationEnvironment environment, RSA responderKey)
    {
        return scenario switch
        {
            WrongKey => new SimulatedNode("E", responderKey, environment.Node("E").CertificatePem),
            OtherNode => environment.Node("F"),
            SelfSigned => new SimulatedNode("E", responderKey, SelfSignedCertificate.CreatePem("E", responderKey)),
            _ => throw new ArgumentException($"Unknown scenario {scenario}", nameof(scenario)),
        };
    }
}
