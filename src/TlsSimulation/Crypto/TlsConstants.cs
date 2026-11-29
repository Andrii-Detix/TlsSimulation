namespace TlsSimulation.Crypto;

public static class TlsConstants
{
    public const int RandomLength = 32;
    public const int PremasterSecretLength = 48;
    public const int MasterSecretLength = 48;
    public const int WriteKeyLength = 32;
    public const int WriteIvLength = 12;
    public const int AuthenticationTagLength = 16;
    public const int RsaKeySize = 2048;
    public const string MasterSecretLabel = "master secret";
    public const string KeyExpansionLabel = "key expansion";
    public const string ReadyText = "ready";
}
