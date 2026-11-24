namespace TlsSimulation.Network;

public static class PacketFragmenter
{
    public static IReadOnlyList<Packet> Split(ReadOnlySpan<byte> data, int packetSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(packetSize);

        var total = Math.Max(1, (data.Length + packetSize - 1) / packetSize);
        var packets = new List<Packet>(total);

        for (var index = 0; index < total; index++)
        {
            var start = index * packetSize;
            var end = Math.Min(start + packetSize, data.Length);
            packets.Add(new Packet(index + 1, total, [.. data[start..end]]));
        }

        return packets;
    }

    public static byte[] Reassemble(IReadOnlyList<Packet> packets)
    {
        EnsureComplete(packets);

        return [.. packets.SelectMany(packet => packet.Payload)];
    }

    private static void EnsureComplete(IReadOnlyList<Packet> packets)
    {
        if (packets.Count == 0)
        {
            throw new InvalidOperationException("There are no packets to reassemble");
        }

        var total = packets[0].Total;

        if (packets.Count != total)
        {
            throw new InvalidOperationException(
                $"Expected {total} packets but received {packets.Count}");
        }

        for (var index = 0; index < packets.Count; index++)
        {
            EnsureInPlace(packets[index], index + 1, total);
        }
    }

    private static void EnsureInPlace(Packet packet, int expectedSequence, int expectedTotal)
    {
        if (packet.Sequence != expectedSequence || packet.Total != expectedTotal)
        {
            throw new InvalidOperationException(
                $"Expected packet {expectedSequence}/{expectedTotal} "
                + $"but received {packet.Sequence}/{packet.Total}");
        }
    }
}
