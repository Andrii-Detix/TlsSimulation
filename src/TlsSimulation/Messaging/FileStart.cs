namespace TlsSimulation.Messaging;

public sealed record FileStart(Guid TransferId, string FileName, long Size, string Sha256) : AppMessage;
