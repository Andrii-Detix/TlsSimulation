using Microsoft.Extensions.Logging;
using TlsSimulation.Messaging;
using TlsSimulation.Network;
using TlsSimulation.Nodes;
using TlsSimulation.Setup;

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

    public async Task<BroadcastReport> BroadcastAsync(SimulatedNode origin, string text, CancellationToken ct)
    {
        var messageId = Guid.NewGuid();
        origin.MarkBroadcastSeen(messageId);

        Queue<(SimulatedNode Sender, SimulatedNode Receiver, int Hop)> queue = [];
        EnqueueNeighbours(queue, origin, null, 1);

        List<(string Receiver, int Hop)> firstDeliveries = [];
        var transmissions = 0;

        while (queue.TryDequeue(out var step))
        {
            await TransmitAsync(queue, firstDeliveries, step, new BroadcastMessage(messageId, origin.Id, step.Hop, text), ct);
            transmissions++;
        }

        List<string> reached = [.. firstDeliveries.Select(delivery => delivery.Receiver)];
        var hops = firstDeliveries.Select(delivery => delivery.Hop).DefaultIfEmpty(0).Max();

        return new BroadcastReport(messageId, origin.Id, reached, hops, transmissions - reached.Count, FindUnreachable(origin, reached));
    }

    private async Task TransmitAsync(
        Queue<(SimulatedNode Sender, SimulatedNode Receiver, int Hop)> queue,
        List<(string Receiver, int Hop)> firstDeliveries,
        (SimulatedNode Sender, SimulatedNode Receiver, int Hop) step,
        BroadcastMessage message,
        CancellationToken ct)
    {
        var received = ExpectBroadcast(step.Receiver, step.Sender, await _messenger.SendAsync(step.Sender, step.Receiver, message, ct));

        if (Receive(queue, step.Sender, step.Receiver, received))
        {
            firstDeliveries.Add((step.Receiver.Id, received.Hop));
        }
    }

    private static BroadcastMessage ExpectBroadcast(SimulatedNode receiver, SimulatedNode sender, AppMessage message)
    {
        return message as BroadcastMessage ?? throw new TlsSimulationException(
            SimulationFailure.ProtocolViolation,
            $"{receiver.Id} received an unexpected message from {sender.Id} instead of a broadcast message");
    }

    private bool Receive(
        Queue<(SimulatedNode Sender, SimulatedNode Receiver, int Hop)> queue,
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
        EnqueueNeighbours(queue, receiver, sender.Id, received.Hop + 1);

        return true;
    }

    private void EnqueueNeighbours(
        Queue<(SimulatedNode Sender, SimulatedNode Receiver, int Hop)> queue,
        SimulatedNode sender,
        string? excludedNeighbour,
        int hop)
    {
        foreach (var neighbour in _topology.NeighboursOf(sender.Id).Where(id => id != excludedNeighbour))
        {
            queue.Enqueue((sender, _nodes[neighbour], hop));
        }
    }

    private List<string> FindUnreachable(SimulatedNode origin, List<string> reached)
    {
        return [.. _topology.Nodes.Where(id => id != origin.Id && !reached.Contains(id)).Order(StringComparer.Ordinal)];
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[broadcast] {Receiver} received \"{Text}\" from {Origin} via {Sender} (hop {Hop})")]
    private partial void LogBroadcastReceived(string receiver, string text, string origin, string sender, int hop);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[broadcast] {Receiver} dropped duplicate {MessageId} from {Sender}")]
    private partial void LogDuplicateDropped(string receiver, Guid messageId, string sender);
}
