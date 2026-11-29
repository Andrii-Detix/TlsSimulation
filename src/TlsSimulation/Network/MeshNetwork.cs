using Microsoft.Extensions.Logging;

namespace TlsSimulation.Network;

public sealed partial class MeshNetwork(
    Topology topology,
    RadioLink link,
    ILogger<MeshNetwork> logger)
{
    private const string PathSeparator = " -> ";

    private readonly Topology _topology = topology;
    private readonly RadioLink _link = link;
    private readonly ILogger<MeshNetwork> _logger = logger;

    public async Task<byte[]> SendAsync(
        string from,
        string to,
        byte[] data,
        string label,
        CancellationToken ct)
    {
        var path = _topology.FindShortestPath(from, to);
        LogRoute(string.Join(PathSeparator, path), path.Count - 1, data.Length, label);

        var delivered = data;

        for (var hop = 0; hop < path.Count - 1; hop++)
        {
            var sender = path[hop];
            var receiver = path[hop + 1];
            delivered = await _link.TransmitAsync(sender, receiver, delivered, ct);
        }

        return delivered;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Route {Path} ({Hops} hops, {Bytes} B, {Label})")]
    private partial void LogRoute(string path, int hops, int bytes, string label);
}
