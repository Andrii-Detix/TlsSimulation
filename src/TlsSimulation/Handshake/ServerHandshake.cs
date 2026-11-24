using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Extensions.Logging;
using TlsSimulation.Crypto;
using TlsSimulation.Nodes;
using TlsSimulation.Protocol;
using TlsSimulation.Setup;

namespace TlsSimulation.Handshake;

public sealed partial class ServerHandshake(SimulatedNode server, string clientId, ILogger logger)
{
    private const int LoggedRandomLength = 6;
    private const string RandomSuffix = "…";

    private static readonly byte[] ReadyBytes = Encoding.UTF8.GetBytes(TlsConstants.ReadyText);

    private readonly SimulatedNode _server = server;
    private readonly string _clientId = clientId;
    private readonly ILogger _logger = logger;

    private byte[]? _clientRandom;
    private byte[]? _serverRandom;
    private SecureSession? _session;
    private bool _isComplete;

    public SecureSession Session
    {
        get
        {
            if (!_isComplete || _session is null)
            {
                throw new InvalidOperationException("The handshake is not complete");
            }

            return _session;
        }
    }

    public ServerHello HandleClientHello(ClientHello hello)
    {
        if (_serverRandom is not null)
        {
            throw new InvalidOperationException("The ClientHello was already handled");
        }

        if (hello.Random.Length != TlsConstants.RandomLength)
        {
            throw new TlsSimulationException(
                SimulationFailure.HandshakeFailed,
                $"ClientHello from {_clientId} carries a random value of the wrong length");
        }

        var serverRandom = RandomNumberGenerator.GetBytes(TlsConstants.RandomLength);
        _clientRandom = hello.Random;
        _serverRandom = serverRandom;
        LogServerHello(_server.Id, _clientId, FormatRandom(serverRandom), ReadCertificateSubject());

        return new ServerHello(serverRandom, _server.CertificatePem);
    }

    public void HandleClientKeyExchange(ClientKeyExchange message)
    {
        var clientRandom = _clientRandom
            ?? throw new InvalidOperationException("The ClientHello has not been handled");
        var serverRandom = _serverRandom
            ?? throw new InvalidOperationException("The ClientHello has not been handled");

        if (_session is not null)
        {
            throw new InvalidOperationException("The ClientKeyExchange was already handled");
        }

        var premaster = DecryptPremaster(message);

        try
        {
            DeriveSession(premaster, clientRandom, serverRandom);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(premaster);
        }
    }

    public Finished HandleClientFinished(Finished finished)
    {
        var session = _session
            ?? throw new InvalidOperationException("The ClientKeyExchange has not been handled");

        if (_isComplete)
        {
            throw new InvalidOperationException("The ClientFinished was already handled");
        }

        if (!IsReady(session, finished))
        {
            throw new TlsSimulationException(
                SimulationFailure.HandshakeFailed,
                $"Finished from {_clientId} could not be verified");
        }

        var response = new Finished(session.Protect(ReadyBytes));
        LogFinished(_server.Id, _clientId);
        _isComplete = true;

        return response;
    }

    private void DeriveSession(byte[] premaster, byte[] clientRandom, byte[] serverRandom)
    {
        LogPremasterDecrypted(_server.Id);

        var keys = SessionKeys.Derive(premaster, clientRandom, serverRandom);
        LogKeysDerived(_server.Id);
        _session = SecureSession.ForServer(_clientId, keys);
    }

    private byte[] DecryptPremaster(ClientKeyExchange message)
    {
        byte[] premaster;

        try
        {
            premaster = _server.DecryptPremaster(message.EncryptedPremaster);
        }
        catch (CryptographicException)
        {
            throw CreatePremasterFailure();
        }

        if (premaster.Length != TlsConstants.PremasterSecretLength)
        {
            CryptographicOperations.ZeroMemory(premaster);
            throw CreatePremasterFailure();
        }

        return premaster;
    }

    private TlsSimulationException CreatePremasterFailure()
    {
        return new TlsSimulationException(
            SimulationFailure.HandshakeFailed,
            $"Premaster secret from {_clientId} could not be decrypted");
    }

    private string ReadCertificateSubject()
    {
        using var certificate = X509Certificate2.CreateFromPem(_server.CertificatePem);

        return certificate.Subject;
    }

    private static bool IsReady(SecureSession session, Finished finished)
    {
        try
        {
            var plaintext = session.Unprotect(finished.Record);

            return CryptographicOperations.FixedTimeEquals(plaintext, ReadyBytes);
        }
        catch (TlsSimulationException ex) when (ex.Failure == SimulationFailure.RecordRejected)
        {
            return false;
        }
    }

    private static string FormatRandom(byte[] random)
    {
        return Convert.ToHexStringLower(random.AsSpan(0, LoggedRandomLength)) + RandomSuffix;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[2] {Server} -> {Client}: ServerHello random={Random} with certificate {Subject}")]
    private partial void LogServerHello(string server, string client, string random, string subject);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[4] {Server} decrypted the premaster secret with its private key")]
    private partial void LogPremasterDecrypted(string server);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[5] {Node} derived AES-256-GCM session keys " +
            "from client random, server random and premaster")]
    private partial void LogKeysDerived(string node);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[6] {Sender} -> {Receiver}: Finished (\"ready\" encrypted with the session key)")]
    private partial void LogFinished(string sender, string receiver);
}
