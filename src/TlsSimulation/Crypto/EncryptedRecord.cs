namespace TlsSimulation.Crypto;

public sealed record EncryptedRecord(long Sequence, byte[] Ciphertext, byte[] Tag);
