using Microsoft.Extensions.Logging;
using TlsSimulation.Broadcast;
using TlsSimulation.Chat;
using TlsSimulation.FileTransfer;
using TlsSimulation.Handshake;
using TlsSimulation.Messaging;
using TlsSimulation.Network;
using TlsSimulation.Nodes;
using TlsSimulation.Pki;

namespace TlsSimulation.Setup;

public sealed class SimulationEnvironment : IDisposable
{
    private SimulationEnvironment(
        SimulationSettings settings,
        Topology topology,
        MeshNetwork network,
        CertificateAuthorityClient certificateAuthority,
        HandshakeRunner handshakes,
        SecureMessenger messenger,
        ChatService chat,
        FileTransferService files,
        BroadcastService broadcasts,
        ILoggerFactory loggerFactory,
        IReadOnlyDictionary<string, SimulatedNode> nodes)
    {
        Settings = settings;
        Topology = topology;
        Network = network;
        CertificateAuthority = certificateAuthority;
        Handshakes = handshakes;
        Messenger = messenger;
        Chat = chat;
        Files = files;
        Broadcasts = broadcasts;
        LoggerFactory = loggerFactory;
        Nodes = nodes;
    }

    public SimulationSettings Settings { get; }

    public Topology Topology { get; }

    public MeshNetwork Network { get; }

    public CertificateAuthorityClient CertificateAuthority { get; }

    public HandshakeRunner Handshakes { get; }

    public SecureMessenger Messenger { get; }

    public ChatService Chat { get; }

    public FileTransferService Files { get; }

    public BroadcastService Broadcasts { get; }

    public ILoggerFactory LoggerFactory { get; }

    public IReadOnlyDictionary<string, SimulatedNode> Nodes { get; }

    public static async Task<SimulationEnvironment> CreateAsync(
        SimulationSettings settings,
        HttpClient certificateAuthorityHttpClient,
        ILoggerFactory loggerFactory,
        TimeProvider timeProvider,
        CancellationToken ct)
    {
        var topology = Topology.Parse(settings.Nodes, settings.Links);
        var radioLink = new RadioLink(
            settings.PacketSize,
            TimeSpan.FromMilliseconds(settings.PacketDelayMilliseconds),
            timeProvider,
            loggerFactory.CreateLogger<RadioLink>());
        var network = new MeshNetwork(
            topology,
            radioLink,
            loggerFactory.CreateLogger<MeshNetwork>());
        var certificateAuthority = new CertificateAuthorityClient(certificateAuthorityHttpClient);
        var nodeFactory = new NodeFactory(
            certificateAuthority,
            loggerFactory.CreateLogger<NodeFactory>());
        var nodes = await CreateNodesAsync(settings.Nodes, nodeFactory, ct);
        var handshakes = new HandshakeRunner(network, certificateAuthority, loggerFactory);
        var messenger = new SecureMessenger(
            network,
            handshakes,
            loggerFactory.CreateLogger<SecureMessenger>());
        var chat = new ChatService(messenger, loggerFactory.CreateLogger<ChatService>());
        var files = new FileTransferService(
            messenger,
            settings.FileChunkSize,
            settings.ReceivedFilesDirectory,
            loggerFactory.CreateLogger<FileTransferService>());
        var broadcasts = new BroadcastService(
            topology,
            messenger,
            nodes,
            loggerFactory.CreateLogger<BroadcastService>());

        return new SimulationEnvironment(
            settings,
            topology,
            network,
            certificateAuthority,
            handshakes,
            messenger,
            chat,
            files,
            broadcasts,
            loggerFactory,
            nodes);
    }

    public SimulatedNode Node(string id)
    {
        return Nodes.TryGetValue(id, out var node)
            ? node
            : throw new ArgumentException($"Unknown node {id}", nameof(id));
    }

    public void Dispose()
    {
        DisposeAll(Nodes.Values);
    }

    private static async Task<Dictionary<string, SimulatedNode>> CreateNodesAsync(
        IEnumerable<string> nodeIds,
        NodeFactory nodeFactory,
        CancellationToken ct)
    {
        Dictionary<string, SimulatedNode> nodes = [];

        try
        {
            foreach (var nodeId in nodeIds)
            {
                nodes.Add(nodeId, await nodeFactory.CreateAsync(nodeId, ct));
            }
        }
        catch
        {
            DisposeAll(nodes.Values);
            throw;
        }

        return nodes;
    }

    private static void DisposeAll(IEnumerable<SimulatedNode> nodes)
    {
        foreach (var node in nodes)
        {
            node.Dispose();
        }
    }
}
