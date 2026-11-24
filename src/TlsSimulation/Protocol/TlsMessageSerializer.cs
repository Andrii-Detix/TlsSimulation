using System.Text.Json;
using TlsSimulation.Setup;

namespace TlsSimulation.Protocol;

public static class TlsMessageSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static byte[] Serialize(TlsMessage message)
    {
        return JsonSerializer.SerializeToUtf8Bytes<TlsMessage>(message, Options);
    }

    public static TMessage Deserialize<TMessage>(byte[] data)
        where TMessage : TlsMessage
    {
        var expected = typeof(TMessage).Name;
        var message = ReadMessage(data, expected);

        return message as TMessage ?? throw new TlsSimulationException(
            SimulationFailure.ProtocolViolation,
            $"Expected {expected} but received {message.GetType().Name}");
    }

    private static TlsMessage ReadMessage(byte[] data, string expected)
    {
        TlsMessage? message;

        try
        {
            message = JsonSerializer.Deserialize<TlsMessage>(data, Options);
        }
        catch (JsonException)
        {
            throw CreateMalformedException(expected);
        }
        catch (NotSupportedException)
        {
            throw CreateMalformedException(expected);
        }

        return message ?? throw CreateMalformedException(expected);
    }

    private static TlsSimulationException CreateMalformedException(string expected)
    {
        return new TlsSimulationException(
            SimulationFailure.ProtocolViolation,
            $"Malformed {expected} message");
    }
}
