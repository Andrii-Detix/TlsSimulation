namespace TlsSimulation.CertificateAuthority.Issuance;

public sealed class InvalidCertificateRequestException(string message) : Exception(message);
