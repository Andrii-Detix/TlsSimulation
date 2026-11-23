using System.Security.Cryptography;

namespace TlsSimulation.Nodes;

public sealed class SimulatedNode(string id, RSA privateKey, string certificatePem) : IDisposable
{
    private readonly RSA _privateKey = privateKey;

    public string Id { get; } = id;

    public string CertificatePem { get; } = certificatePem;

    public byte[] DecryptPremaster(byte[] encryptedPremaster)
    {
        return _privateKey.Decrypt(encryptedPremaster, RSAEncryptionPadding.OaepSHA256);
    }

    public void Dispose()
    {
        _privateKey.Dispose();
    }
}
