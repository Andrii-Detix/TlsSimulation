using TlsSimulation.Crypto;

namespace TlsSimulation.Protocol;

public sealed record ApplicationData(EncryptedRecord Record) : TlsMessage;
