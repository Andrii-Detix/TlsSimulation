using Microsoft.Extensions.Logging;
using TlsSimulation.Setup;

namespace TlsSimulation.Scenarios;

public sealed partial class MeshScenario : IScenario
{
    private const string Text = "Привіт, E! Secure hello over 3 hops.";

    public string Name => "mesh";

    public string Description => "Handshake between non-adjacent nodes and a secure chat";

    public async Task RunAsync(SimulationEnvironment environment, CancellationToken ct)
    {
        var logger = environment.LoggerFactory.CreateLogger<MeshScenario>();
        var client = environment.Node(environment.Settings.Scenarios.MeshClient);
        var server = environment.Node(environment.Settings.Scenarios.MeshServer);

        await environment.Handshakes.EstablishAsync(client, server, ct);
        var received = await environment.Chat.SendAsync(client, server, Text, ct);

        if (!string.Equals(received, Text, StringComparison.Ordinal))
        {
            throw new TlsSimulationException(
                SimulationFailure.ScenarioFailed,
                $"{server.Id} received a text from {client.Id} that differs from the text sent");
        }

        LogChatVerified(logger, client.Id, server.Id);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Chat from {Client} to {Server} delivered the text unchanged over the multi-hop route")]
    private static partial void LogChatVerified(ILogger logger, string client, string server);
}
