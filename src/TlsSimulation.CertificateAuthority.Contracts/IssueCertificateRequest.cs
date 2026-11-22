namespace TlsSimulation.CertificateAuthority.Contracts;

public sealed record IssueCertificateRequest(string NodeId, string CsrPem);
