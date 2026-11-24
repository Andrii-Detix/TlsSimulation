using Microsoft.Extensions.Logging;
using TlsSimulation.Nodes;
using TlsSimulation.Setup;

namespace TlsSimulation.Scenarios;

public sealed partial class HandshakeScenario : IScenario
{
    public string Name => "handshake";

    public string Description => "Handshake between two neighbouring nodes and a secure chat in both directions";

    public async Task RunAsync(SimulationEnvironment environment, CancellationToken ct)
    {
        var logger = environment.LoggerFactory.CreateLogger<HandshakeScenario>();
        var client = environment.Node(environment.Settings.Scenarios.DirectClient);
        var server = environment.Node(environment.Settings.Scenarios.DirectServer);

        await environment.Handshakes.EstablishAsync(client, server, ct);
        await SendAndVerifyAsync(environment, client, server, ct);
        await SendAndVerifyAsync(environment, server, client, ct);

        LogChatVerified(logger, client.Id, server.Id);
    }

    private static async Task SendAndVerifyAsync(
        SimulationEnvironment environment,
        SimulatedNode from,
        SimulatedNode to,
        CancellationToken ct)
    {
        var text = $"Hello, {to.Id}! This is {from.Id}.";
        var received = await environment.Chat.SendAsync(from, to, text, ct);

        if (!string.Equals(received, text, StringComparison.Ordinal))
        {
            throw new TlsSimulationException(
                SimulationFailure.ScenarioFailed,
                $"{to.Id} received a text from {from.Id} that differs from the text sent");
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Chat between {First} and {Second} delivered every text unchanged in both directions")]
    private static partial void LogChatVerified(ILogger logger, string first, string second);
}
