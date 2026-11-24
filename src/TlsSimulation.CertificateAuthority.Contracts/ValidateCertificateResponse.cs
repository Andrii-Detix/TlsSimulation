namespace TlsSimulation.CertificateAuthority.Contracts;

public sealed record ValidateCertificateResponse(
    bool IsValid,
    string? Reason,
    string? Subject,
    DateTimeOffset? NotAfter);
