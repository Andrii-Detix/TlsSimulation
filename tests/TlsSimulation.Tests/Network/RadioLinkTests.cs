using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using TlsSimulation.Network;

namespace TlsSimulation.Tests.Network;

public sealed class RadioLinkTests
{
    private const int PacketSize = 4;
    private const int PacketCount = 3;

    private static readonly TimeSpan PacketDelay = TimeSpan.FromSeconds(1);
    private static readonly byte[] Data = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

    [Fact]
    public async Task TransmitAsync_WhenDelayIsAboveZero_CompletesOnlyAfterAllPacketDelaysElapsed()
    {
        // Arrange
        var time = new FakeTimeProvider();
        var sut = new RadioLink(PacketSize, PacketDelay, time, NullLogger<RadioLink>.Instance);
        var completedBeforeLastDelay = new List<bool>();

        // Act
        var transmission = sut.TransmitAsync("alice", "bob", Data, TestContext.Current.CancellationToken);

        for (var i = 0; i < PacketCount - 1; i++)
        {
            time.Advance(PacketDelay);
            completedBeforeLastDelay.Add(transmission.IsCompleted);
        }

        time.Advance(PacketDelay);
        var actual = await transmission;

        // Assert
        Assert.Equal([false, false], completedBeforeLastDelay);
        Assert.Equal(Data, actual);
    }
}
