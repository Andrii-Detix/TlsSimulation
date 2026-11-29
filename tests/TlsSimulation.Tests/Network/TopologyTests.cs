using TlsSimulation.Network;
using TlsSimulation.Setup;

namespace TlsSimulation.Tests.Network;

public sealed class TopologyTests
{
    private static readonly string[] DefaultNodes = ["A", "B", "C", "D", "E", "F"];
    private static readonly string[] DefaultLinks = ["A-B", "B-C", "C-D", "D-E", "B-F", "F-E"];

    public static TheoryData<string[], string[]> MalformedInputs => new()
    {
        { ["A", "B"], ["A-C"] },
        { ["A", "B"], ["A-A"] },
        { ["A", "B"], ["A-B", "B-A"] },
        { ["A", "B"], ["AB"] },
        { ["A", "B", "A"], ["A-B"] },
    };

    [Theory]
    [MemberData(nameof(MalformedInputs))]
    public void Parse_WhenInputIsMalformed_ThrowsInvalidConfiguration(string[] nodes, string[] links)
    {
        // Act
        var ex = Assert.Throws<TlsSimulationException>(() => Topology.Parse(nodes, links));

        // Assert
        Assert.Equal(SimulationFailure.InvalidConfiguration, ex.Failure);
    }

    [Fact]
    public void FindShortestPath_OnDefaultTopology_ReturnsShortestPath()
    {
        // Arrange
        var sut = Topology.Parse(DefaultNodes, DefaultLinks);

        // Act
        var actual = sut.FindShortestPath("A", "E");

        // Assert
        Assert.Equal(["A", "B", "F", "E"], actual);
    }

    [Fact]
    public void FindShortestPath_WhenDestinationUnreachable_ThrowsNoRoute()
    {
        // Arrange
        var sut = Topology.Parse(["A", "B", "C"], ["A-B"]);

        // Act
        var ex = Assert.Throws<TlsSimulationException>(() => sut.FindShortestPath("A", "C"));

        // Assert
        Assert.Equal(SimulationFailure.NoRoute, ex.Failure);
    }
}
