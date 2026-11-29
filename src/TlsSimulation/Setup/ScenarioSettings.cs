using System.ComponentModel.DataAnnotations;
using TlsSimulation.Network;

namespace TlsSimulation.Setup;

public sealed class ScenarioSettings
{
    [Required]
    public string DirectClient { get; set; } = string.Empty;

    [Required]
    public string DirectServer { get; set; } = string.Empty;

    [Required]
    public string MeshClient { get; set; } = string.Empty;

    [Required]
    public string MeshServer { get; set; } = string.Empty;

    [Required]
    public string BroadcastOrigin { get; set; } = string.Empty;

    [Required]
    public string Impostor { get; set; } = string.Empty;

    [Required]
    public string SampleFile { get; set; } = string.Empty;

    public void Validate(Topology topology)
    {
        RequireKnownNodes(topology);
        RequireDirectPairAreNeighbours(topology);
        RequireMeshPairIsMultiHop(topology);
        RequireImpostorIsDistinct();
    }

    private static TlsSimulationException InvalidConfiguration(string message) =>
        new(SimulationFailure.InvalidConfiguration, message);

    private static void RequireKnownNode(Topology topology, string name, string nodeId)
    {
        if (!topology.Nodes.Contains(nodeId))
        {
            throw InvalidConfiguration($"Scenario node {name} refers to unknown node {nodeId}");
        }
    }

    private static void RequireRoute(Topology topology, string from, string to)
    {
        try
        {
            topology.FindShortestPath(from, to);
        }
        catch (TlsSimulationException ex) when (ex.Failure == SimulationFailure.NoRoute)
        {
            throw InvalidConfiguration($"Mesh scenario nodes {from} and {to} are not connected");
        }
    }

    private void RequireKnownNodes(Topology topology)
    {
        RequireKnownNode(topology, nameof(DirectClient), DirectClient);
        RequireKnownNode(topology, nameof(DirectServer), DirectServer);
        RequireKnownNode(topology, nameof(MeshClient), MeshClient);
        RequireKnownNode(topology, nameof(MeshServer), MeshServer);
        RequireKnownNode(topology, nameof(BroadcastOrigin), BroadcastOrigin);
        RequireKnownNode(topology, nameof(Impostor), Impostor);
    }

    private void RequireDirectPairAreNeighbours(Topology topology)
    {
        if (!topology.AreNeighbours(DirectClient, DirectServer))
        {
            throw InvalidConfiguration(
                $"Direct scenario nodes {DirectClient} and {DirectServer} are not neighbours");
        }
    }

    private void RequireMeshPairIsMultiHop(Topology topology)
    {
        if (topology.AreNeighbours(MeshClient, MeshServer))
        {
            throw InvalidConfiguration(
                $"Mesh scenario nodes {MeshClient} and {MeshServer} must not be neighbours");
        }

        RequireRoute(topology, MeshClient, MeshServer);
    }

    private void RequireImpostorIsDistinct()
    {
        if (Impostor == MeshClient || Impostor == MeshServer)
        {
            throw InvalidConfiguration($"Impostor {Impostor} must differ from the mesh scenario nodes");
        }
    }
}
