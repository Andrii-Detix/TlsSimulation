using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace TlsSimulation.Pki;

public static class SelfSignedCertificate
{
    private static readonly DateTimeOffset ValidFrom = DateTimeOffset.UnixEpoch;
    private static readonly DateTimeOffset ValidUntil = new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static string CreatePem(string claimedNodeId, RSA key)
    {
        var request = new CertificateRequest(
            $"CN={claimedNodeId}",
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(ValidFrom, ValidUntil);

        return certificate.ExportCertificatePem();
    }
}
