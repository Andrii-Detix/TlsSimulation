using Microsoft.Extensions.Logging;
using TlsSimulation.Messaging;
using TlsSimulation.Network;
using TlsSimulation.Nodes;
using TlsSimulation.Setup;
using Transmission = (
    TlsSimulation.Nodes.SimulatedNode Sender,
    TlsSimulation.Nodes.SimulatedNode Receiver,
    TlsSimulation.Messaging.BroadcastMessage Message);

namespace TlsSimulation.Broadcast;

public sealed partial class BroadcastService(
    Topology topology,
    SecureMessenger messenger,
    IReadOnlyDictionary<string, SimulatedNode> nodes,
    ILogger<BroadcastService> logger)
{
    private readonly Topology _topology = topology;
    private readonly SecureMessenger _messenger = messenger;
    private readonly IReadOnlyDictionary<string, SimulatedNode> _nodes = nodes;
    private readonly ILogger<BroadcastService> _logger = logger;

    public async Task<BroadcastReport> BroadcastAsync(
        SimulatedNode origin,
        string text,
        CancellationToken ct)
    {
        var message = new BroadcastMessage(Guid.NewGuid(), origin.Id, 1, text);
        origin.MarkBroadcastSeen(message.MessageId);

        Queue<Transmission> queue = [];
        EnqueueNeighbours(queue, origin, null, message);

        List<(string Receiver, int Hop)> firstDeliveries = [];
        var transmissions = 0;

        while (queue.TryDequeue(out var step))
        {
            await TransmitAsync(queue, firstDeliveries, step, ct);
            transmissions++;
        }

        List<string> reached = [.. firstDeliveries.Select(delivery => delivery.Receiver)];
        var hops = firstDeliveries.Select(delivery => delivery.Hop).DefaultIfEmpty(0).Max();
        var duplicatesDropped = transmissions - reached.Count;

        return new BroadcastReport(
            message.MessageId,
            origin.Id,
            reached,
            hops,
            duplicatesDropped,
            FindUnreachable(origin, reached));
    }

    private async Task TransmitAsync(
        Queue<Transmission> queue,
        List<(string Receiver, int Hop)> firstDeliveries,
        Transmission step,
        CancellationToken ct)
    {
        var delivered = await _messenger.SendAsync(step.Sender, step.Receiver, step.Message, ct);
        var received = ExpectBroadcast(step.Receiver, step.Sender, delivered);

        if (Receive(queue, step.Sender, step.Receiver, received))
        {
            firstDeliveries.Add((step.Receiver.Id, received.Hop));
        }
    }

    private static BroadcastMessage ExpectBroadcast(
        SimulatedNode receiver,
        SimulatedNode sender,
        AppMessage message)
    {
        return message as BroadcastMessage ?? throw new TlsSimulationException(
            SimulationFailure.ProtocolViolation,
            $"{receiver.Id} received an unexpected message from {sender.Id} " +
            "instead of a broadcast message");
    }

    private bool Receive(
        Queue<Transmission> queue,
        SimulatedNode sender,
        SimulatedNode receiver,
        BroadcastMessage received)
    {
        if (!receiver.MarkBroadcastSeen(received.MessageId))
        {
            LogDuplicateDropped(receiver.Id, received.MessageId, sender.Id);

            return false;
        }

        LogBroadcastReceived(receiver.Id, received.Text, received.Origin, sender.Id, received.Hop);
        EnqueueNeighbours(queue, receiver, sender.Id, received with { Hop = received.Hop + 1 });

        return true;
    }

    private void EnqueueNeighbours(
        Queue<Transmission> queue,
        SimulatedNode sender,
        string? excludedNeighbour,
        BroadcastMessage message)
    {
        var neighbours = _topology.NeighboursOf(sender.Id).Where(id => id != excludedNeighbour);

        foreach (var neighbour in neighbours)
        {
            queue.Enqueue((sender, _nodes[neighbour], message));
        }
    }

    private List<string> FindUnreachable(SimulatedNode origin, List<string> reached)
    {
        return
        [
            .. _topology.Nodes
                .Where(id => id != origin.Id && !reached.Contains(id))
                .Order(StringComparer.Ordinal)
        ];
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[broadcast] {Receiver} received \"{Text}\" from {Origin} via {Sender} (hop {Hop})")]
    private partial void LogBroadcastReceived(
        string receiver,
        string text,
        string origin,
        string sender,
        int hop);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[broadcast] {Receiver} dropped duplicate {MessageId} from {Sender}")]
    private partial void LogDuplicateDropped(string receiver, Guid messageId, string sender);
}
