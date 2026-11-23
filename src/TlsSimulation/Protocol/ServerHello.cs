namespace TlsSimulation.Protocol;

public sealed record ServerHello(byte[] Random, string CertificatePem) : TlsMessage;
