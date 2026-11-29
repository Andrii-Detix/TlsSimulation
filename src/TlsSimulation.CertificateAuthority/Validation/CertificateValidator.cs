using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using TlsSimulation.CertificateAuthority.Authority;
using TlsSimulation.CertificateAuthority.Contracts;

namespace TlsSimulation.CertificateAuthority.Validation;

public sealed partial class CertificateValidator(
    RootCertificateAuthority authority,
    TimeProvider timeProvider,
    ILogger<CertificateValidator> logger)
{
    private const int ExpectedChainLength = 2;

    private readonly RootCertificateAuthority _authority = authority;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ILogger<CertificateValidator> _logger = logger;

    public ValidateCertificateResponse Validate(string certificatePem, string expectedNodeId)
    {
        var response = Judge(certificatePem, expectedNodeId);
        LogCertificateValidated(expectedNodeId, response.IsValid, response.Reason);
        return response;
    }

    private static ValidateCertificateResponse Invalid(string reason)
    {
        return new ValidateCertificateResponse(false, reason, null, null);
    }

    private static ValidateCertificateResponse Valid(X509Certificate2 certificate)
    {
        return new ValidateCertificateResponse(
            true,
            null,
            certificate.Subject,
            new DateTimeOffset(certificate.NotAfter));
    }

    private static X509Certificate2? ParseOrNull(string certificatePem)
    {
        try
        {
            return X509Certificate2.CreateFromPem(certificatePem);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private ValidateCertificateResponse Judge(string certificatePem, string expectedNodeId)
    {
        using var certificate = ParseOrNull(certificatePem);
        if (certificate is null)
        {
            return Invalid(ValidationReasons.Malformed);
        }

        var now = _timeProvider.GetUtcNow();
        if (now < new DateTimeOffset(certificate.NotBefore))
        {
            return Invalid(ValidationReasons.NotYetValid);
        }

        if (now > new DateTimeOffset(certificate.NotAfter))
        {
            return Invalid(ValidationReasons.Expired);
        }

        if (!IsIssuedByRoot(certificate, now))
        {
            return Invalid(ValidationReasons.UntrustedIssuer);
        }

        return certificate.Subject == $"CN={expectedNodeId}"
            ? Valid(certificate)
            : Invalid(ValidationReasons.SubjectMismatch);
    }

    private bool IsIssuedByRoot(X509Certificate2 certificate, DateTimeOffset now)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(_authority.Certificate);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.DisableCertificateDownloads = true;
        chain.ChainPolicy.VerificationTime = now.UtcDateTime;
        return chain.Build(certificate) && chain.ChainElements.Count == ExpectedChainLength;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Certificate validated: expected node {ExpectedNodeId}, valid {IsValid}, reason {Reason}")]
    private partial void LogCertificateValidated(string expectedNodeId, bool isValid, string? reason);
}
