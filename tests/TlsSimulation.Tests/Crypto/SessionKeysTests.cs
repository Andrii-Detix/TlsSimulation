using TlsSimulation.Crypto;

namespace TlsSimulation.Tests.Crypto;

public sealed class SessionKeysTests
{
    [Fact]
    public void Derive_WhenInputsAreEqual_ReturnsEqualKeysWithExpectedLengths()
    {
        // Arrange
        var premaster = Filled(TlsConstants.PremasterSecretLength, 1);
        var clientRandom = Filled(TlsConstants.RandomLength, 2);
        var serverRandom = Filled(TlsConstants.RandomLength, 3);

        // Act
        var first = SessionKeys.Derive(premaster, clientRandom, serverRandom);
        var actual = SessionKeys.Derive(premaster, clientRandom, serverRandom);

        // Assert
        Assert.Equal(first.ClientWriteKey, actual.ClientWriteKey);
        Assert.Equal(first.ServerWriteKey, actual.ServerWriteKey);
        Assert.Equal(first.ClientWriteIv, actual.ClientWriteIv);
        Assert.Equal(first.ServerWriteIv, actual.ServerWriteIv);
        Assert.Equal(32, actual.ClientWriteKey.Length);
        Assert.Equal(32, actual.ServerWriteKey.Length);
        Assert.Equal(12, actual.ClientWriteIv.Length);
        Assert.Equal(12, actual.ServerWriteIv.Length);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Derive_WhenOneInputChanges_ChangesAllFourValues(int changedInput)
    {
        // Arrange
        var inputs = new[]
        {
            Filled(TlsConstants.PremasterSecretLength, 1),
            Filled(TlsConstants.RandomLength, 2),
            Filled(TlsConstants.RandomLength, 3),
        };
        var baseline = SessionKeys.Derive(inputs[0], inputs[1], inputs[2]);
        inputs[changedInput][0] ^= 0x01;

        // Act
        var actual = SessionKeys.Derive(inputs[0], inputs[1], inputs[2]);

        // Assert
        Assert.NotEqual(baseline.ClientWriteKey, actual.ClientWriteKey);
        Assert.NotEqual(baseline.ServerWriteKey, actual.ServerWriteKey);
        Assert.NotEqual(baseline.ClientWriteIv, actual.ClientWriteIv);
        Assert.NotEqual(baseline.ServerWriteIv, actual.ServerWriteIv);
    }

    private static byte[] Filled(int length, byte value)
    {
        var bytes = new byte[length];
        Array.Fill(bytes, value);
        return bytes;
    }
}
