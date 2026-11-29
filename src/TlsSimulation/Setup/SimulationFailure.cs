namespace TlsSimulation.Setup;

public enum SimulationFailure
{
    InvalidConfiguration,
    NoRoute,
    CertificateAuthorityUnavailable,
    CertificateIssuanceFailed,
    CertificateRejected,
    HandshakeFailed,
    ProtocolViolation,
    RecordRejected,
    FileIntegrityFailed,
    ScenarioFailed,
}
