namespace TlsSimulation.Broadcast;

public sealed record BroadcastReport(
    Guid MessageId,
    string Origin,
    IReadOnlyList<string> Reached,
    int Hops,
    int DuplicatesDropped,
    IReadOnlyList<string> Unreachable);
