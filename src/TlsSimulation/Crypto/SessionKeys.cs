using System.Security.Cryptography;

namespace TlsSimulation.Crypto;

public sealed record SessionKeys(
    byte[] ClientWriteKey,
    byte[] ServerWriteKey,
    byte[] ClientWriteIv,
    byte[] ServerWriteIv)
{
    private const int KeyBlockLength = (TlsConstants.WriteKeyLength + TlsConstants.WriteIvLength) * 2;

    public static SessionKeys Derive(
        ReadOnlySpan<byte> premasterSecret,
        ReadOnlySpan<byte> clientRandom,
        ReadOnlySpan<byte> serverRandom)
    {
        var masterSecret = TlsPrf.Derive(
            premasterSecret,
            TlsConstants.MasterSecretLabel,
            [.. clientRandom, .. serverRandom],
            TlsConstants.MasterSecretLength);
        var keyBlock = TlsPrf.Derive(
            masterSecret,
            TlsConstants.KeyExpansionLabel,
            [.. serverRandom, .. clientRandom],
            KeyBlockLength);
        CryptographicOperations.ZeroMemory(masterSecret);

        const int serverKeyStart = TlsConstants.WriteKeyLength;
        const int clientIvStart = serverKeyStart + TlsConstants.WriteKeyLength;
        const int serverIvStart = clientIvStart + TlsConstants.WriteIvLength;

        var keys = new SessionKeys(
            keyBlock[..serverKeyStart],
            keyBlock[serverKeyStart..clientIvStart],
            keyBlock[clientIvStart..serverIvStart],
            keyBlock[serverIvStart..]);
        CryptographicOperations.ZeroMemory(keyBlock);

        return keys;
    }
}
