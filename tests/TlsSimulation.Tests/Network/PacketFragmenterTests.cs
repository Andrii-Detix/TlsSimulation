using TlsSimulation.Network;

namespace TlsSimulation.Tests.Network;

public sealed class PacketFragmenterTests
{
    private const string MissingPacket = "MissingPacket";
    private const string ReorderedPacket = "ReorderedPacket";
    private const int PacketSize = 4;

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(10)]
    public void Split_WhenDataHasAnyLength_ReturnsOrderedPacketsThatReassembleToTheData(int length)
    {
        // Arrange
        var data = CreateData(length);
        var expectedPackets = Math.Max(1, (int)Math.Ceiling(length / (double)PacketSize));

        // Act
        var actual = PacketFragmenter.Split(data, PacketSize);

        // Assert
        Assert.Equal(expectedPackets, actual.Count);
        Assert.All(actual, packet => Assert.True(packet.Payload.Length <= PacketSize));
        Assert.All(actual, packet => Assert.Equal(expectedPackets, packet.Total));
        Assert.Equal(Enumerable.Range(1, expectedPackets), actual.Select(packet => packet.Sequence));
        Assert.Equal(data, PacketFragmenter.Reassemble(actual));
    }

    [Theory]
    [InlineData(MissingPacket)]
    [InlineData(ReorderedPacket)]
    public void Reassemble_WhenPacketsAreNotCompleteAndInOrder_ThrowsInvalidOperationException(string scenario)
    {
        // Arrange
        var packets = PacketFragmenter.Split(CreateData(10), PacketSize);
        var damaged = Damage(scenario, packets);

        // Act
        var ex = Record.Exception(() => PacketFragmenter.Reassemble(damaged));

        // Assert
        Assert.IsType<InvalidOperationException>(ex);
    }

    private static List<Packet> Damage(string scenario, IReadOnlyList<Packet> packets)
    {
        List<Packet> damaged = [.. packets];

        switch (scenario)
        {
            case MissingPacket:
                damaged.RemoveAt(1);
                break;
            case ReorderedPacket:
                (damaged[0], damaged[1]) = (damaged[1], damaged[0]);
                break;
            default:
                throw new ArgumentException($"Unknown scenario {scenario}", nameof(scenario));
        }

        return damaged;
    }

    private static byte[] CreateData(int length)
    {
        var data = new byte[length];

        for (var i = 0; i < length; i++)
        {
            data[i] = (byte)(i + 1);
        }

        return data;
    }
}
