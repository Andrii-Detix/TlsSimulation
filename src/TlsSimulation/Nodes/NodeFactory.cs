using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;
using TlsSimulation.Crypto;
using TlsSimulation.Pki;
using TlsSimulation.Setup;

namespace TlsSimulation.Nodes;

public sealed partial class NodeFactory(
    CertificateAuthorityClient certificateAuthority,
    ILogger<NodeFactory> logger)
{
    private const string ValidUntilFormat = "u";

    private readonly CertificateAuthorityClient _certificateAuthority = certificateAuthority;
    private readonly ILogger<NodeFactory> _logger = logger;

    public async Task<SimulatedNode> CreateAsync(string nodeId, CancellationToken ct)
    {
        var key = RSA.Create(TlsConstants.RsaKeySize);

        return await CreateNodeOrDisposeKeyAsync(nodeId, key, ct);
    }

    private async Task<SimulatedNode> CreateNodeOrDisposeKeyAsync(
        string nodeId,
        RSA key,
        CancellationToken ct)
    {
        try
        {
            var csrPem = CertificateSigningRequest.CreatePem(nodeId, key);
            var certificatePem = await _certificateAuthority.IssueCertificateAsync(
                nodeId,
                csrPem,
                ct);
            LogCertificateReceived(nodeId, certificatePem);

            return new SimulatedNode(nodeId, key, certificatePem);
        }
        catch
        {
            key.Dispose();
            throw;
        }
    }

    private void LogCertificateReceived(string nodeId, string certificatePem)
    {
        using var certificate = LoadCertificate(certificatePem);
        var validUntil = certificate.NotAfter
            .ToUniversalTime()
            .ToString(ValidUntilFormat, CultureInfo.InvariantCulture);

        LogCertificateReceived(nodeId, certificate.Subject, validUntil);
    }

    private static X509Certificate2 LoadCertificate(string certificatePem)
    {
        try
        {
            return X509Certificate2.CreateFromPem(certificatePem);
        }
        catch (CryptographicException)
        {
            throw new TlsSimulationException(
                SimulationFailure.ProtocolViolation,
                "Certificate authority sent an unreadable certificate");
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Node {NodeId} received certificate {Subject}, valid until {NotAfter}")]
    private partial void LogCertificateReceived(string nodeId, string subject, string notAfter);
}
