using System.Text;
using TlsSimulation.Protocol;
using TlsSimulation.Setup;

namespace TlsSimulation.Tests.Protocol;

public sealed class TlsMessageSerializerTests
{
    private const string OtherMessageType = "OtherMessageType";
    private const string MalformedJson = "MalformedJson";
    private const string NullJson = "NullJson";
    private const string UnknownMessageType = "UnknownMessageType";
    private const string MissingDiscriminator = "MissingDiscriminator";

    [Theory]
    [InlineData(OtherMessageType)]
    [InlineData(MalformedJson)]
    [InlineData(NullJson)]
    [InlineData(UnknownMessageType)]
    [InlineData(MissingDiscriminator)]
    public void Deserialize_WhenBytesAreNotTheExpectedMessage_ThrowsProtocolViolation(string scenario)
    {
        // Arrange
        var data = CreateBytes(scenario);

        // Act
        var ex = Assert.Throws<TlsSimulationException>(() => TlsMessageSerializer.Deserialize<ClientHello>(data));

        // Assert
        Assert.Equal(SimulationFailure.ProtocolViolation, ex.Failure);
    }

    private static byte[] CreateBytes(string scenario)
    {
        return scenario switch
        {
            OtherMessageType => TlsMessageSerializer.Serialize(new ServerHello([1, 2, 3], "pem")),
            MalformedJson => Encoding.UTF8.GetBytes("{\"type\":\"ClientHello\",\"random\":"),
            NullJson => Encoding.UTF8.GetBytes("null"),
            UnknownMessageType => Encoding.UTF8.GetBytes("{\"type\":\"Unknown\"}"),
            MissingDiscriminator => Encoding.UTF8.GetBytes("{\"random\":\"AQID\"}"),
            _ => throw new ArgumentException($"Unknown scenario {scenario}", nameof(scenario)),
        };
    }
}
