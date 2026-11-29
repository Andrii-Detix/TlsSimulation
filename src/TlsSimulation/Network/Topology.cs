using TlsSimulation.Setup;

namespace TlsSimulation.Network;

public sealed class Topology
{
    private const char LinkSeparator = '-';
    private const int LinkPartCount = 2;

    private readonly Dictionary<string, SortedSet<string>> _neighbours;

    private Topology(IReadOnlyList<string> nodes, Dictionary<string, SortedSet<string>> neighbours)
    {
        Nodes = nodes;
        _neighbours = neighbours;
    }

    public IReadOnlyList<string> Nodes { get; }

    public static Topology Parse(IReadOnlyList<string> nodes, IReadOnlyList<string> links)
    {
        var neighbours = CreateNodeMap(nodes);

        foreach (var link in links)
        {
            AddLink(neighbours, link);
        }

        return new Topology([.. nodes], neighbours);
    }

    public IReadOnlyList<string> NeighboursOf(string node) => [.. Require(node)];

    public bool AreNeighbours(string a, string b) => Require(a).Contains(b);

    public IReadOnlyList<string> FindShortestPath(string from, string to)
    {
        Require(from);
        Require(to);

        Dictionary<string, string> previous = [];
        HashSet<string> visited = [from];
        Queue<string> queue = [];
        queue.Enqueue(from);

        while (queue.TryDequeue(out var current))
        {
            if (current == to)
            {
                return BuildPath(previous, from, to);
            }

            Visit(current, previous, visited, queue);
        }

        throw new TlsSimulationException(SimulationFailure.NoRoute, $"No route from {from} to {to}");
    }

    private static Dictionary<string, SortedSet<string>> CreateNodeMap(IReadOnlyList<string> nodes)
    {
        Dictionary<string, SortedSet<string>> neighbours = [];

        foreach (var node in nodes)
        {
            if (string.IsNullOrWhiteSpace(node))
            {
                throw InvalidConfiguration("A node id must not be empty");
            }

            if (!neighbours.TryAdd(node, new SortedSet<string>(StringComparer.Ordinal)))
            {
                throw InvalidConfiguration($"Node {node} is defined more than once");
            }
        }

        return neighbours;
    }

    private static void AddLink(Dictionary<string, SortedSet<string>> neighbours, string link)
    {
        var (first, second) = ParseLink(link);

        if (!neighbours.TryGetValue(first, out var firstNeighbours)
            || !neighbours.TryGetValue(second, out var secondNeighbours))
        {
            throw InvalidConfiguration($"Link {link} refers to an unknown node");
        }

        if (first == second)
        {
            throw InvalidConfiguration($"Link {link} connects a node to itself");
        }

        if (!firstNeighbours.Add(second))
        {
            throw InvalidConfiguration($"Link {link} is defined more than once");
        }

        secondNeighbours.Add(first);
    }

    private static (string First, string Second) ParseLink(string link)
    {
        var parts = link.Split(LinkSeparator);

        if (parts.Length != LinkPartCount || parts.Any(string.IsNullOrWhiteSpace))
        {
            throw InvalidConfiguration($"Link {link} is not in the form X-Y");
        }

        return (parts[0], parts[1]);
    }

    private static List<string> BuildPath(Dictionary<string, string> previous, string from, string to)
    {
        List<string> path = [to];
        var current = to;

        while (current != from)
        {
            current = previous[current];
            path.Add(current);
        }

        path.Reverse();

        return path;
    }

    private static TlsSimulationException InvalidConfiguration(string message) =>
        new(SimulationFailure.InvalidConfiguration, message);

    private void Visit(
        string current,
        Dictionary<string, string> previous,
        HashSet<string> visited,
        Queue<string> queue)
    {
        foreach (var neighbour in _neighbours[current])
        {
            if (visited.Add(neighbour))
            {
                previous[neighbour] = current;
                queue.Enqueue(neighbour);
            }
        }
    }

    private SortedSet<string> Require(string node) =>
        _neighbours.TryGetValue(node, out var neighbours)
            ? neighbours
            : throw new ArgumentException($"Unknown node {node}", nameof(node));
}
