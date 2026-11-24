using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using TlsSimulation.Setup;

namespace TlsSimulation.Crypto;

public sealed class SecureSession
{
    private const int SequenceLength = sizeof(long);

    private readonly byte[] _writeKey;
    private readonly byte[] _writeIv;
    private readonly byte[] _readKey;
    private readonly byte[] _readIv;
    private long _sendSequence;
    private long _receiveSequence;

    private SecureSession(string peerId, byte[] writeKey, byte[] writeIv, byte[] readKey, byte[] readIv)
    {
        PeerId = peerId;
        _writeKey = writeKey;
        _writeIv = writeIv;
        _readKey = readKey;
        _readIv = readIv;
    }

    public string PeerId { get; }

    public static SecureSession ForClient(string peerId, SessionKeys keys) =>
        new(peerId, keys.ClientWriteKey, keys.ClientWriteIv, keys.ServerWriteKey, keys.ServerWriteIv);

    public static SecureSession ForServer(string peerId, SessionKeys keys) =>
        new(peerId, keys.ServerWriteKey, keys.ServerWriteIv, keys.ClientWriteKey, keys.ClientWriteIv);

    public EncryptedRecord Protect(ReadOnlySpan<byte> plaintext)
    {
        var sequence = _sendSequence;
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TlsConstants.AuthenticationTagLength];

        using var aes = new AesGcm(_writeKey, TlsConstants.AuthenticationTagLength);
        aes.Encrypt(
            BuildNonce(_writeIv, sequence),
            plaintext,
            ciphertext,
            tag,
            SequenceBytes(sequence));
        _sendSequence++;

        return new EncryptedRecord(sequence, ciphertext, tag);
    }

    public byte[] Unprotect(EncryptedRecord record)
    {
        if (record.Sequence != _receiveSequence)
        {
            throw CreateUnexpectedSequenceFailure(record.Sequence);
        }

        var plaintext = Decrypt(record);
        _receiveSequence++;

        return plaintext;
    }

    private byte[] Decrypt(EncryptedRecord record)
    {
        var plaintext = new byte[record.Ciphertext.Length];

        try
        {
            using var aes = new AesGcm(_readKey, TlsConstants.AuthenticationTagLength);
            aes.Decrypt(
                BuildNonce(_readIv, record.Sequence),
                record.Ciphertext,
                record.Tag,
                plaintext,
                SequenceBytes(record.Sequence));
        }
        catch (AuthenticationTagMismatchException)
        {
            throw RecordAuthenticationFailed();
        }

        return plaintext;
    }

    private TlsSimulationException CreateUnexpectedSequenceFailure(long actualSequence) =>
        new(
            SimulationFailure.RecordRejected,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Unexpected record sequence {actualSequence}, expected {_receiveSequence}"));

    private static TlsSimulationException RecordAuthenticationFailed() =>
        new(SimulationFailure.RecordRejected, "Record authentication failed");

    private static byte[] SequenceBytes(long sequence)
    {
        var bytes = new byte[SequenceLength];
        BinaryPrimitives.WriteInt64BigEndian(bytes, sequence);
        return bytes;
    }

    private static byte[] BuildNonce(byte[] iv, long sequence)
    {
        var nonce = (byte[])iv.Clone();
        var sequenceBytes = SequenceBytes(sequence);
        var offset = nonce.Length - SequenceLength;

        for (var i = 0; i < SequenceLength; i++)
        {
            nonce[offset + i] ^= sequenceBytes[i];
        }

        return nonce;
    }
}
