using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;
using TlsSimulation.CertificateAuthority.Authority;

namespace TlsSimulation.CertificateAuthority.Issuance;

public sealed partial class LeafCertificateIssuer(
    RootCertificateAuthority authority,
    IOptions<CertificateAuthorityOptions> options,
    TimeProvider timeProvider,
    ILogger<LeafCertificateIssuer> logger)
{
    private const int SerialNumberSize = 16;
    private const byte SerialNumberPositiveMask = 0x7F;
    private const string ServerAuthOid = "1.3.6.1.5.5.7.3.1";

    private readonly RootCertificateAuthority _authority = authority;
    private readonly CertificateAuthorityOptions _options = options.Value;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ILogger<LeafCertificateIssuer> _logger = logger;

    public X509Certificate2 Issue(string nodeId, string csrPem)
    {
        ValidateNodeId(nodeId);
        var request = LoadRequest(csrPem);
        ValidateSubject(request, nodeId);
        AddExtensions(request);

        var notBefore = TruncateToSeconds(_timeProvider.GetUtcNow());
        var notAfter = notBefore.AddDays(_options.LeafValidityDays);
        var certificate = request.Create(
            _authority.Certificate,
            notBefore,
            notAfter,
            CreateSerialNumber());
        LogCertificateIssued(nodeId, certificate.SerialNumber, certificate.NotAfter.ToUniversalTime());
        return certificate;
    }

    private static void ValidateNodeId(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId) || !nodeId.All(char.IsLetterOrDigit))
        {
            throw new InvalidCertificateRequestException(
                "The node id must be non-empty and consist of letters and digits only.");
        }
    }

    private static CertificateRequest LoadRequest(string csrPem)
    {
        try
        {
            return CertificateRequest.LoadSigningRequestPem(
                csrPem,
                HashAlgorithmName.SHA256,
                signerSignaturePadding: RSASignaturePadding.Pkcs1);
        }
        catch (CryptographicException)
        {
            throw new InvalidCertificateRequestException(
                "The certificate signing request is malformed or its signature is invalid.");
        }
    }

    private static void ValidateSubject(CertificateRequest request, string nodeId)
    {
        if (request.SubjectName.Name != $"CN={nodeId}")
        {
            throw new InvalidCertificateRequestException(
                $"The subject of the certificate signing request does not match the node id {nodeId}.");
        }
    }

    private static byte[] CreateSerialNumber()
    {
        var serial = RandomNumberGenerator.GetBytes(SerialNumberSize);
        serial[0] &= SerialNumberPositiveMask;
        return serial;
    }

    private static DateTimeOffset TruncateToSeconds(DateTimeOffset value)
    {
        return new DateTimeOffset(
            value.Year,
            value.Month,
            value.Day,
            value.Hour,
            value.Minute,
            value.Second,
            TimeSpan.Zero);
    }

    private void AddExtensions(CertificateRequest request)
    {
        const X509KeyUsageFlags keyUsage =
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment;
        var extensions = request.CertificateExtensions;

        extensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        extensions.Add(new X509KeyUsageExtension(keyUsage, true));
        extensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ServerAuthOid)], false));
        extensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
        extensions.Add(
            X509AuthorityKeyIdentifierExtension.CreateFromCertificate(_authority.Certificate, true, false));
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Certificate issued: node {NodeId}, serial {Serial}, not after {NotAfter}")]
    private partial void LogCertificateIssued(string nodeId, string serial, DateTime notAfter);
}
