using Microsoft.Extensions.Logging;
using TlsSimulation.Messaging;
using TlsSimulation.Nodes;
using TlsSimulation.Setup;

namespace TlsSimulation.Chat;

public sealed partial class ChatService(SecureMessenger messenger, ILogger<ChatService> logger)
{
    private readonly SecureMessenger _messenger = messenger;
    private readonly ILogger<ChatService> _logger = logger;

    public async Task<string> SendAsync(
        SimulatedNode from,
        SimulatedNode to,
        string text,
        CancellationToken ct)
    {
        var received = await _messenger.SendAsync(from, to, new ChatMessage(text), ct);

        if (received is not ChatMessage chat)
        {
            throw new TlsSimulationException(
                SimulationFailure.ProtocolViolation,
                $"{to.Id} received an unexpected message from {from.Id} instead of a chat message");
        }

        LogChatReceived(to.Id, from.Id, chat.Text);

        return chat.Text;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[chat] {Receiver} received from {Sender}: \"{Text}\"")]
    private partial void LogChatReceived(string receiver, string sender, string text);
}
