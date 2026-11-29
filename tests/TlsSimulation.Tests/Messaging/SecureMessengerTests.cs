using TlsSimulation.Messaging;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.Messaging;

public sealed class SecureMessengerTests
{
    private static readonly string[] Nodes = ["A", "B", "C", "D", "E", "F"];
    private static readonly string[] Links = ["A-B", "B-C", "C-D", "D-E", "B-F", "F-E"];

    [Fact]
    public async Task SendAsync_WithoutSession_PerformsHandshakeAndDeliversMessage()
    {
        // Arrange
        using var testEnvironment = await TestEnvironment.CreateAsync(Nodes, Links, TestContext.Current.CancellationToken);
        var sut = testEnvironment.Environment.Messenger;
        var sender = testEnvironment.Environment.Node("A");
        var receiver = testEnvironment.Environment.Node("E");

        // Act
        var actual = await sut.SendAsync(sender, receiver, new ChatMessage("Hello, E"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new ChatMessage("Hello, E"), actual);
        Assert.True(sender.TryGetSession("E", out _));
        Assert.True(receiver.TryGetSession("A", out _));
    }
}
