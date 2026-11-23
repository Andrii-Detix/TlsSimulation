namespace TlsSimulation.Protocol;

public sealed record ClientKeyExchange(byte[] EncryptedPremaster) : TlsMessage;
