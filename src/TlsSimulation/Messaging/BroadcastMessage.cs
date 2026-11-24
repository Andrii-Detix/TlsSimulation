namespace TlsSimulation.Messaging;

public sealed record BroadcastMessage(Guid MessageId, string Origin, int Hop, string Text) : AppMessage;
