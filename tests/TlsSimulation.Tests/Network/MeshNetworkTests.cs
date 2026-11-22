using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using TlsSimulation.Network;

namespace TlsSimulation.Tests.Network;

public sealed class MeshNetworkTests
{
    private const int PacketSize = 3;

    private static readonly string[] DefaultNodes = ["A", "B", "C", "D", "E", "F"];
    private static readonly string[] DefaultLinks = ["A-B", "B-C", "C-D", "D-E", "B-F", "F-E"];
    private static readonly byte[] Data = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

    [Fact]
    public async Task SendAsync_OverMultiHopPath_ReturnsBytesEqualToInput()
    {
        // Arrange
        var topology = Topology.Parse(DefaultNodes, DefaultLinks);
        var link = new RadioLink(PacketSize, TimeSpan.Zero, new FakeTimeProvider(), NullLogger<RadioLink>.Instance);
        var sut = new MeshNetwork(topology, link, NullLogger<MeshNetwork>.Instance);

        // Act
        var actual = await sut.SendAsync("A", "E", Data, "test", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(Data, actual);
    }
}
