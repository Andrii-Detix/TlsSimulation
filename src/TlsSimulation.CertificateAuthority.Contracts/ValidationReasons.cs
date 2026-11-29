namespace TlsSimulation.CertificateAuthority.Contracts;

public static class ValidationReasons
{
    public const string Malformed = "Malformed";
    public const string NotYetValid = "NotYetValid";
    public const string Expired = "Expired";
    public const string UntrustedIssuer = "UntrustedIssuer";
    public const string SubjectMismatch = "SubjectMismatch";
}
