using TlsSimulation.Setup;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.Broadcast;

public sealed class BroadcastServiceTests
{
    private static readonly string[] DefaultNodes = ["A", "B", "C", "D", "E", "F"];
    private static readonly string[] DefaultLinks = ["A-B", "B-C", "C-D", "D-E", "B-F", "F-E"];

    public static TheoryData<string[], string[], string[], int, int, string[]> TopologyCases => new()
    {
        { ["A", "B", "C", "D", "E"], ["A-B", "B-C", "C-D", "D-A"], ["B", "D", "C"], 2, 2, ["E"] },
        { ["A", "B", "C"], ["A-B", "B-C", "C-A"], ["B", "C"], 1, 2, [] },
    };

    [Fact]
    public async Task BroadcastAsync_OnDefaultTopology_ReachesEveryNodeOverNeighbourSessionsOnly()
    {
        // Arrange
        using var testEnvironment = await TestEnvironment.CreateAsync(DefaultNodes, DefaultLinks, TestContext.Current.CancellationToken);
        var environment = testEnvironment.Environment;
        var sut = environment.Broadcasts;

        // Act
        var actual = await sut.BroadcastAsync(environment.Node("A"), "Hello everyone", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["B", "C", "F", "D", "E"], actual.Reached);
        Assert.Equal(3, actual.Hops);
        Assert.Equal(2, actual.DuplicatesDropped);
        Assert.Empty(actual.Unreachable);

        Assert.Empty(SessionPairsBetweenNonNeighbours(environment));
    }

    [Theory]
    [MemberData(nameof(TopologyCases))]
    public async Task BroadcastAsync_OnTopologyCase_ReportsReachedDuplicatesAndUnreachable(
        string[] nodes,
        string[] links,
        string[] expectedReached,
        int expectedHops,
        int expectedDuplicates,
        string[] expectedUnreachable)
    {
        // Arrange
        using var testEnvironment = await TestEnvironment.CreateAsync(nodes, links, TestContext.Current.CancellationToken);
        var environment = testEnvironment.Environment;
        var sut = environment.Broadcasts;

        // Act
        var actual = await sut.BroadcastAsync(environment.Node("A"), "Hello everyone", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expectedReached.Order(StringComparer.Ordinal), actual.Reached.Order(StringComparer.Ordinal));
        Assert.Equal(expectedHops, actual.Hops);
        Assert.Equal(expectedDuplicates, actual.DuplicatesDropped);
        Assert.Equal(expectedUnreachable, actual.Unreachable);
    }

    private static List<string> SessionPairsBetweenNonNeighbours(SimulationEnvironment environment)
    {
        return [.. DefaultNodes
            .SelectMany(first => DefaultNodes.Where(second => second != first).Select(second => (First: first, Second: second)))
            .Where(pair => environment.Node(pair.First).TryGetSession(pair.Second, out _))
            .Where(pair => !environment.Topology.AreNeighbours(pair.First, pair.Second))
            .Select(pair => $"{pair.First}-{pair.Second}")];
    }
}
