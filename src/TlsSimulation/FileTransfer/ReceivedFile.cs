namespace TlsSimulation.FileTransfer;

public sealed record ReceivedFile(string Path, long Size, string Sha256);
