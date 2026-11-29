using Microsoft.Extensions.Logging;

namespace TlsSimulation.Network;

public sealed partial class RadioLink(
    int packetSize,
    TimeSpan packetDelay,
    TimeProvider timeProvider,
    ILogger<RadioLink> logger)
{
    private readonly int _packetSize = packetSize;
    private readonly TimeSpan _packetDelay = packetDelay;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ILogger<RadioLink> _logger = logger;

    public async Task<byte[]> TransmitAsync(
        string from,
        string to,
        byte[] data,
        CancellationToken ct)
    {
        var sent = PacketFragmenter.Split(data, _packetSize);
        List<Packet> received = [];

        foreach (var packet in sent)
        {
            await WaitForPacketAsync(ct);
            LogPacket(from, to, packet.Sequence, packet.Total, packet.Payload.Length);
            received.Add(packet);
        }

        var reassembled = PacketFragmenter.Reassemble(received);
        LogTransmitted(from, to, reassembled.Length, received.Count);

        return reassembled;
    }

    private async Task WaitForPacketAsync(CancellationToken ct)
    {
        if (_packetDelay > TimeSpan.Zero)
        {
            await Task.Delay(_packetDelay, _timeProvider, ct);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "{From} -> {To}: packet {Sequence}/{Total} ({Size} B)")]
    private partial void LogPacket(string from, string to, int sequence, int total, int size);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "{From} -> {To}: {Bytes} B in {Packets} packets")]
    private partial void LogTransmitted(string from, string to, int bytes, int packets);
}
