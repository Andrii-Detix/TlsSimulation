using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Extensions.Logging;
using TlsSimulation.CertificateAuthority.Contracts;
using TlsSimulation.Crypto;
using TlsSimulation.Nodes;
using TlsSimulation.Pki;
using TlsSimulation.Protocol;
using TlsSimulation.Setup;

namespace TlsSimulation.Handshake;

public sealed partial class ClientHandshake(
    SimulatedNode client,
    string expectedServerId,
    CertificateAuthorityClient certificateAuthority,
    ILogger logger)
{
    private const int LoggedRandomLength = 6;
    private const string RandomSuffix = "…";
    private const string ValidResult = "valid";

    private static readonly byte[] ReadyBytes = Encoding.UTF8.GetBytes(TlsConstants.ReadyText);

    private readonly SimulatedNode _client = client;
    private readonly string _expectedServerId = expectedServerId;
    private readonly CertificateAuthorityClient _certificateAuthority = certificateAuthority;
    private readonly ILogger _logger = logger;

    private byte[]? _clientRandom;
    private SecureSession? _session;

    public ClientHello CreateClientHello()
    {
        if (_clientRandom is not null)
        {
            throw new InvalidOperationException("The ClientHello was already created");
        }

        var clientRandom = RandomNumberGenerator.GetBytes(TlsConstants.RandomLength);
        _clientRandom = clientRandom;
        LogClientHello(_client.Id, _expectedServerId, FormatRandom(clientRandom));

        return new ClientHello(clientRandom);
    }

    public async Task<ClientKeyExchange> HandleServerHelloAsync(ServerHello hello, CancellationToken ct)
    {
        var clientRandom = _clientRandom
            ?? throw new InvalidOperationException("The ClientHello has not been created");

        EnsureServerHelloNotHandled();
        EnsureRandomLength(hello);

        await VerifyCertificateAsync(hello.CertificatePem, ct);

        var premaster = RandomNumberGenerator.GetBytes(TlsConstants.PremasterSecretLength);

        try
        {
            return ExchangeKeys(hello, clientRandom, premaster);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(premaster);
        }
    }

    public Finished CreateFinished()
    {
        var session = RequireSession();
        var finished = new Finished(session.Protect(ReadyBytes));
        LogFinished(_client.Id, _expectedServerId);

        return finished;
    }

    public SecureSession HandleServerFinished(Finished finished)
    {
        var session = RequireSession();

        if (!IsReady(session, finished))
        {
            throw new TlsSimulationException(
                SimulationFailure.HandshakeFailed,
                $"Finished from {_expectedServerId} could not be verified");
        }

        return session;
    }

    private void EnsureServerHelloNotHandled()
    {
        if (_session is not null)
        {
            throw new InvalidOperationException("The ServerHello was already handled");
        }
    }

    private void EnsureRandomLength(ServerHello hello)
    {
        if (hello.Random.Length != TlsConstants.RandomLength)
        {
            throw new TlsSimulationException(
                SimulationFailure.HandshakeFailed,
                $"ServerHello from {_expectedServerId} carries a random value of the wrong length");
        }
    }

    private ClientKeyExchange ExchangeKeys(ServerHello hello, byte[] clientRandom, byte[] premaster)
    {
        var encryptedPremaster = EncryptPremaster(hello.CertificatePem, premaster);
        LogClientKeyExchange(_client.Id, _expectedServerId, premaster.Length);

        var keys = SessionKeys.Derive(premaster, clientRandom, hello.Random);
        LogKeysDerived(_client.Id);
        _session = SecureSession.ForClient(_expectedServerId, keys);

        return new ClientKeyExchange(encryptedPremaster);
    }

    private async Task VerifyCertificateAsync(string certificatePem, CancellationToken ct)
    {
        var validation = await _certificateAuthority.ValidateAsync(
            certificatePem,
            _expectedServerId,
            ct);
        LogCertificateVerified(_client.Id, _expectedServerId, DescribeResult(validation));

        if (!validation.IsValid)
        {
            throw new TlsSimulationException(
                SimulationFailure.CertificateRejected,
                $"Certificate presented for {_expectedServerId} was rejected by the CA: {validation.Reason}");
        }
    }

    private byte[] EncryptPremaster(string certificatePem, byte[] premaster)
    {
        using var certificate = LoadCertificate(certificatePem);
        using var publicKey = certificate.GetRSAPublicKey()
            ?? throw new TlsSimulationException(
                SimulationFailure.CertificateRejected,
                $"Certificate presented for {_expectedServerId} carries no RSA public key");

        return publicKey.Encrypt(premaster, RSAEncryptionPadding.OaepSHA256);
    }

    private X509Certificate2 LoadCertificate(string certificatePem)
    {
        try
        {
            return X509Certificate2.CreateFromPem(certificatePem);
        }
        catch (CryptographicException)
        {
            throw new TlsSimulationException(
                SimulationFailure.CertificateRejected,
                $"Certificate presented for {_expectedServerId} could not be read");
        }
    }

    private SecureSession RequireSession()
    {
        return _session
            ?? throw new InvalidOperationException("The ServerHello has not been handled");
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

    private static string DescribeResult(ValidateCertificateResponse validation)
    {
        return validation.IsValid ? ValidResult : $"rejected ({validation.Reason})";
    }

    private static string FormatRandom(byte[] random)
    {
        return Convert.ToHexStringLower(random.AsSpan(0, LoggedRandomLength)) + RandomSuffix;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[1] {Client} -> {Server}: ClientHello random={Random}")]
    private partial void LogClientHello(string client, string server, string random);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[3] {Client} verified certificate of {Server} at the CA: {Result}")]
    private partial void LogCertificateVerified(string client, string server, string result);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[4] {Client} -> {Server}: ClientKeyExchange " +
            "({Length} B premaster encrypted with the certificate public key)")]
    private partial void LogClientKeyExchange(string client, string server, int length);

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
