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

    private static X509Certificate2 CreateRoot(
        CertificateAuthorityOptions options,
        TimeProvider timeProvider)
    {
        using var key = RSA.Create(options.RootKeySize);
        var request = new CertificateRequest(
            options.RootSubjectName,
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        AddExtensions(request);

        var notBefore = TruncateToSeconds(timeProvider.GetUtcNow());
        return request.CreateSelfSigned(notBefore, notBefore.AddDays(options.RootValidityDays));
    }

    private static void AddExtensions(CertificateRequest request)
    {
        const X509KeyUsageFlags keyUsage = X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign;
        var extensions = request.CertificateExtensions;

        extensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        extensions.Add(new X509KeyUsageExtension(keyUsage, true));
        extensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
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

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Root certificate created: subject {Subject}, thumbprint {Thumbprint}")]
    private partial void LogRootCreated(string subject, string thumbprint);
}
