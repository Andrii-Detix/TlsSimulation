using Microsoft.Extensions.Configuration;
using TlsSimulation.Network;
using TlsSimulation.Setup;

namespace TlsSimulation.Tests.Setup;

public sealed class SimulationSettingsTests
{
    private const string SolutionFileName = "TlsSimulation.slnx";

    [Fact]
    public void Load_OnShippedAppSettings_ReturnsConnectedTopologyThatIsNotFullyConnected()
    {
        // Arrange
        var configuration = new ConfigurationBuilder().AddJsonFile(FindShippedAppSettings()).Build();

        // Act
        var actual = SimulationSettings.Load(configuration);

        // Assert
        var topology = Topology.Parse(actual.Nodes, actual.Links);
        var first = topology.Nodes[0];
        Assert.True(topology.Nodes.Count >= 5);
        Assert.Contains(
            topology.Nodes,
            a => topology.Nodes.Any(b => a != b && !topology.AreNeighbours(a, b)));
        Assert.All(topology.Nodes, node => Assert.NotEmpty(topology.FindShortestPath(first, node)));
    }

    private static string FindShippedAppSettings()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (!File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
        {
            directory = directory.Parent ?? throw new InvalidOperationException($"{SolutionFileName} not found");
        }

        return Path.Combine(directory.FullName, "src", "TlsSimulation", "appsettings.json");
    }
}
