using Microsoft.Extensions.Logging;
using TlsSimulation.Handshake;
using TlsSimulation.Network;
using TlsSimulation.Nodes;
using TlsSimulation.Protocol;
using TlsSimulation.Setup;

namespace TlsSimulation.Messaging;

public sealed partial class SecureMessenger(
    MeshNetwork network,
    HandshakeRunner handshakes,
    ILogger<SecureMessenger> logger)
{
    private readonly MeshNetwork _network = network;
    private readonly HandshakeRunner _handshakes = handshakes;
    private readonly ILogger<SecureMessenger> _logger = logger;

    public async Task EnsureSessionAsync(SimulatedNode from, SimulatedNode to, CancellationToken ct)
    {
        if (!from.TryGetSession(to.Id, out _))
        {
            await _handshakes.EstablishAsync(from, to, ct);
        }
    }

    public ApplicationData Seal(SimulatedNode from, string toId, AppMessage message)
    {
        if (!from.TryGetSession(toId, out var session))
        {
            throw new InvalidOperationException($"No secure session between {from.Id} and {toId}");
        }

        return new ApplicationData(session.Protect(AppMessageSerializer.Serialize(message)));
    }

    public AppMessage Open(SimulatedNode receiver, string senderId, byte[] delivered)
    {
        var data = TlsMessageSerializer.Deserialize<ApplicationData>(delivered);

        if (!receiver.TryGetSession(senderId, out var session))
        {
            throw new TlsSimulationException(
                SimulationFailure.RecordRejected,
                $"No secure session between {receiver.Id} and {senderId}");
        }

        var plaintext = session.Unprotect(data.Record);
        LogRecordOpened(receiver.Id, senderId, data.Record.Sequence, data.Record.Ciphertext.Length);

        return AppMessageSerializer.Deserialize(plaintext);
    }

    public async Task<AppMessage> SendAsync(
        SimulatedNode from,
        SimulatedNode to,
        AppMessage message,
        CancellationToken ct)
    {
        await EnsureSessionAsync(from, to, ct);

        var sealedMessage = Seal(from, to.Id, message);
        var delivered = await _network.SendAsync(
            from.Id,
            to.Id,
            TlsMessageSerializer.Serialize(sealedMessage),
            nameof(ApplicationData),
            ct);

        return Open(to, from.Id, delivered);
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "{Receiver} opened a record from {Sender} (sequence {Sequence}, {Length} B ciphertext)")]
    private partial void LogRecordOpened(string receiver, string sender, long sequence, int length);
}
