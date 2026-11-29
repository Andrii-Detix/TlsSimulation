using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.Chat;

public sealed class ChatServiceTests
{
    private static readonly string[] Nodes = ["A", "B", "C", "D", "E", "F"];
    private static readonly string[] Links = ["A-B", "B-C", "C-D", "D-E", "B-F", "F-E"];

    [Fact]
    public async Task SendAsync_WithNonAsciiText_DeliversTextUnchanged()
    {
        // Arrange
        const string text = "Привіт, E! Secure hello over 3 hops.";
        using var testEnvironment = await TestEnvironment.CreateAsync(Nodes, Links, TestContext.Current.CancellationToken);
        var sut = testEnvironment.Environment.Chat;
        var sender = testEnvironment.Environment.Node("A");
        var receiver = testEnvironment.Environment.Node("E");

        // Act
        var actual = await sut.SendAsync(sender, receiver, text, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(text, actual);
    }
}
