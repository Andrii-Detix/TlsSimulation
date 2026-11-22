namespace TlsSimulation.Setup;

public sealed class TlsSimulationException(SimulationFailure failure, string message) : Exception(message)
{
    public SimulationFailure Failure { get; } = failure;
}
