namespace TlsSimulation.Protocol;

public sealed record ClientHello(byte[] Random) : TlsMessage;
