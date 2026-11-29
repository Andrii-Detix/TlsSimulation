using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace TlsSimulation.Pki;

public static class CertificateSigningRequest
{
    public static string CreatePem(string nodeId, RSA key)
    {
        var request = new CertificateRequest(
            $"CN={nodeId}",
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        return request.CreateSigningRequestPem();
    }
}
