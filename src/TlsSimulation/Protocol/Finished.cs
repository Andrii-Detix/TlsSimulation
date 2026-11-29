using TlsSimulation.Crypto;

namespace TlsSimulation.Protocol;

public sealed record Finished(EncryptedRecord Record) : TlsMessage;
