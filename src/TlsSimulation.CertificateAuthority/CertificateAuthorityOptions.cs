using System.ComponentModel.DataAnnotations;

namespace TlsSimulation.CertificateAuthority;

public sealed record CertificateAuthorityOptions
{
    public const string SectionName = "CertificateAuthority";

    [Required]
    public string RootSubjectName { get; init; } = string.Empty;

    [Range(2048, 4096)]
    public int RootKeySize { get; init; }

    [Range(1, 3650)]
    public int RootValidityDays { get; init; }

    [Range(1, 365)]
    public int LeafValidityDays { get; init; }
}
