using Microsoft.Extensions.Logging;
using TlsSimulation.Setup;

namespace TlsSimulation.Scenarios;

public sealed partial class BroadcastScenario : IScenario
{
    private const string Text = "Network check";

    public string Name => "broadcast";

    public string Description => "Hop-by-hop broadcast over neighbour sessions with duplicate suppression";

    public async Task RunAsync(SimulationEnvironment environment, CancellationToken ct)
    {
        var logger = environment.LoggerFactory.CreateLogger<BroadcastScenario>();
        var origin = environment.Node(environment.Settings.Scenarios.BroadcastOrigin);

        var report = await environment.Broadcasts.BroadcastAsync(origin, Text, ct);

        LogReport(
            logger,
            report.Origin,
            FormatNodes(report.Reached),
            report.Hops,
            report.DuplicatesDropped,
            FormatNodes(report.Unreachable));

        if (report.Reached.Count == 0)
        {
            throw new TlsSimulationException(
                SimulationFailure.ScenarioFailed,
                $"The broadcast from {origin.Id} reached no node");
        }
    }

    private static string FormatNodes(IReadOnlyList<string> nodes)
    {
        return nodes.Count == 0 ? "none" : string.Join(", ", nodes);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Broadcast from {Origin} reached {Reached}; hops {Hops}; " +
            "duplicates dropped {DuplicatesDropped}; unreachable {Unreachable}")]
    private static partial void LogReport(
        ILogger logger,
        string origin,
        string reached,
        int hops,
        int duplicatesDropped,
        string unreachable);
}
