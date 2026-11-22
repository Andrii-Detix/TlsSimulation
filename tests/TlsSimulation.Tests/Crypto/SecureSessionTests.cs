using TlsSimulation.Crypto;
using TlsSimulation.Setup;

namespace TlsSimulation.Tests.Crypto;

public sealed class SecureSessionTests
{
    private const string FlippedCiphertext = "FlippedCiphertext";
    private const string FlippedTag = "FlippedTag";
    private const string Replayed = "Replayed";
    private const string OutOfOrder = "OutOfOrder";

    private static readonly byte[] Plaintext = [1, 2, 3, 4, 5, 6, 7, 8];

    [Fact]
    public void Unprotect_WhenRecordComesFromThePeer_ReturnsPlaintextAndRejectsOwnRecord()
    {
        // Arrange
        var (client, server) = CreateSessions();

        // Act
        var atServer = server.Unprotect(client.Protect(Plaintext));
        var atClient = client.Unprotect(server.Protect(Plaintext));
        var ex = Assert.Throws<TlsSimulationException>(() => client.Unprotect(client.Protect(Plaintext)));

        // Assert
        Assert.Equal(Plaintext, atServer);
        Assert.Equal(Plaintext, atClient);
        Assert.Equal(SimulationFailure.RecordRejected, ex.Failure);
    }

    [Theory]
    [InlineData(FlippedCiphertext)]
    [InlineData(FlippedTag)]
    [InlineData(Replayed)]
    [InlineData(OutOfOrder)]
    public void Unprotect_WhenRecordIsInvalid_ThrowsRecordRejectedAndAcceptsNextGenuineRecord(string scenario)
    {
        // Arrange
        var (client, sut) = CreateSessions();
        var first = client.Protect(Plaintext);
        var second = client.Protect(Plaintext);
        var (invalid, genuine) = PrepareScenario(scenario, sut, first, second);

        // Act
        var ex = Assert.Throws<TlsSimulationException>(() => sut.Unprotect(invalid));
        var actual = sut.Unprotect(genuine);

        // Assert
        Assert.Equal(SimulationFailure.RecordRejected, ex.Failure);
        Assert.Equal(Plaintext, actual);
    }

    [Fact]
    public void Protect_WhenPlaintextIsTheSame_ReturnsDifferentCiphertexts()
    {
        // Arrange
        var (sut, _) = CreateSessions();

        // Act
        var first = sut.Protect(Plaintext);
        var actual = sut.Protect(Plaintext);

        // Assert
        Assert.NotEqual(first.Ciphertext, actual.Ciphertext);
    }

    private static (SecureSession Client, SecureSession Server) CreateSessions()
    {
        var keys = SessionKeys.Derive(
            Filled(TlsConstants.PremasterSecretLength, 1),
            Filled(TlsConstants.RandomLength, 2),
            Filled(TlsConstants.RandomLength, 3));

        return (SecureSession.ForClient("server", keys), SecureSession.ForServer("client", keys));
    }

    private static (EncryptedRecord Invalid, EncryptedRecord Genuine) PrepareScenario(
        string scenario,
        SecureSession receiver,
        EncryptedRecord first,
        EncryptedRecord second)
    {
        switch (scenario)
        {
            case FlippedCiphertext:
                return (new EncryptedRecord(first.Sequence, FlipFirstBit(first.Ciphertext), first.Tag), first);
            case FlippedTag:
                return (new EncryptedRecord(first.Sequence, first.Ciphertext, FlipFirstBit(first.Tag)), first);
            case Replayed:
                receiver.Unprotect(first);
                return (first, second);
            case OutOfOrder:
                return (second, first);
            default:
                throw new ArgumentException($"Unknown scenario {scenario}", nameof(scenario));
        }
    }

    private static byte[] FlipFirstBit(byte[] bytes)
    {
        byte[] flipped = [.. bytes];
        flipped[0] ^= 0x01;
        return flipped;
    }

    private static byte[] Filled(int length, byte value)
    {
        var bytes = new byte[length];
        Array.Fill(bytes, value);
        return bytes;
    }
}
