namespace TlsSimulation.Messaging;

public sealed record FileChunk(Guid TransferId, int Index, byte[] Data) : AppMessage;
