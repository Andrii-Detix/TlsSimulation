namespace TlsSimulation.CertificateAuthority.Contracts;

public sealed record ValidateCertificateRequest(string CertificatePem, string ExpectedNodeId);
