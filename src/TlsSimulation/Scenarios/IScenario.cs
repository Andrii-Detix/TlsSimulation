using TlsSimulation.Setup;

namespace TlsSimulation.Scenarios;

public interface IScenario
{
    string Name { get; }

    string Description { get; }

    Task RunAsync(SimulationEnvironment environment, CancellationToken ct);
}
