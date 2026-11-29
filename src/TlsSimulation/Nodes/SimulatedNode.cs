using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using TlsSimulation.Crypto;

namespace TlsSimulation.Nodes;

public sealed class SimulatedNode(string id, RSA privateKey, string certificatePem) : IDisposable
{
    private readonly RSA _privateKey = privateKey;
    private readonly Dictionary<string, SecureSession> _sessions = [];
    private readonly HashSet<Guid> _seenBroadcasts = [];

    public string Id { get; } = id;

    public string CertificatePem { get; } = certificatePem;

    public byte[] DecryptPremaster(byte[] encryptedPremaster)
    {
        return _privateKey.Decrypt(encryptedPremaster, RSAEncryptionPadding.OaepSHA256);
    }

    public void StoreSession(SecureSession session)
    {
        _sessions[session.PeerId] = session;
    }

    public bool TryGetSession(string peerId, [NotNullWhen(true)] out SecureSession? session)
    {
        return _sessions.TryGetValue(peerId, out session);
    }

    public bool MarkBroadcastSeen(Guid messageId)
    {
        return _seenBroadcasts.Add(messageId);
    }

    public void Dispose()
    {
        _privateKey.Dispose();
    }
}
