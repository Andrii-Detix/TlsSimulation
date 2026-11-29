namespace TlsSimulation.Scenarios;

public static class ScenarioCatalog
{
    public static IReadOnlyList<IScenario> All { get; } = [
        new HandshakeScenario(),
        new MeshScenario(),
        new FileTransferScenario(),
        new BroadcastScenario(),
        new ImpostorScenario(),
        new TamperScenario(),
    ];

    public static IScenario? Find(string name)
    {
        return All.FirstOrDefault(scenario =>
            string.Equals(scenario.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
