using System.Text.Json;
using TlsSimulation.Setup;

namespace TlsSimulation.Messaging;

public static class AppMessageSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static byte[] Serialize(AppMessage message)
    {
        return JsonSerializer.SerializeToUtf8Bytes(message, Options);
    }

    public static AppMessage Deserialize(byte[] data)
    {
        AppMessage? message;

        try
        {
            message = JsonSerializer.Deserialize<AppMessage>(data, Options);
        }
        catch (JsonException)
        {
            throw CreateMalformedException();
        }
        catch (NotSupportedException)
        {
            throw CreateMalformedException();
        }

        return message ?? throw CreateMalformedException();
    }

    private static TlsSimulationException CreateMalformedException()
    {
        return new TlsSimulationException(
            SimulationFailure.ProtocolViolation,
            "Malformed application message");
    }
}
