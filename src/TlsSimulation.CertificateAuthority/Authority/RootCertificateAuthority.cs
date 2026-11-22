using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;

namespace TlsSimulation.CertificateAuthority.Authority;

public sealed partial class RootCertificateAuthority : IDisposable
{
    private readonly ILogger<RootCertificateAuthority> _logger;

    public RootCertificateAuthority(
        IOptions<CertificateAuthorityOptions> options,
        TimeProvider timeProvider,
        ILogger<RootCertificateAuthority> logger)
    {
        _logger = logger;
        Certificate = CreateRoot(options.Value, timeProvider);
        CertificatePem = Certificate.ExportCertificatePem();
        LogRootCreated(Certificate.Subject, Certificate.Thumbprint);
    }

    public X509Certificate2 Certificate { get; }

    public string CertificatePem { get; }

    public void Dispose()
    {
        Certificate.Dispose();
    }

    private static X509Certificate2 CreateRoot(CertificateAuthorityOptions options, TimeProvider timeProvider)
    {
        using var key = RSA.Create(options.RootKeySize);
        var request = new CertificateRequest(options.RootSubjectName, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));

        var now = timeProvider.GetUtcNow();
        var notBefore = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, TimeSpan.Zero);
        return request.CreateSelfSigned(notBefore, notBefore.AddDays(options.RootValidityDays));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Root certificate created: subject {Subject}, thumbprint {Thumbprint}")]
    private partial void LogRootCreated(string subject, string thumbprint);
}
