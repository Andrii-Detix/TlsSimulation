using Microsoft.Extensions.Logging;
using TlsSimulation.Network;
using TlsSimulation.Nodes;
using TlsSimulation.Pki;
using TlsSimulation.Protocol;

namespace TlsSimulation.Handshake;

public sealed partial class HandshakeRunner(
    MeshNetwork network,
    CertificateAuthorityClient certificateAuthority,
    ILoggerFactory loggerFactory)
{
    private readonly MeshNetwork _network = network;
    private readonly CertificateAuthorityClient _certificateAuthority = certificateAuthority;
    private readonly ILoggerFactory _loggerFactory = loggerFactory;
    private readonly ILogger _logger = loggerFactory.CreateLogger<HandshakeRunner>();

    public Task EstablishAsync(SimulatedNode client, SimulatedNode server, CancellationToken ct)
    {
        return EstablishAsync(client, server, server.Id, ct);
    }

    public async Task EstablishAsync(
        SimulatedNode client,
        SimulatedNode responder,
        string expectedServerId,
        CancellationToken ct)
    {
        var clientRole = new ClientHandshake(
            client,
            expectedServerId,
            _certificateAuthority,
            _loggerFactory.CreateLogger<ClientHandshake>());
        var serverRole = new ServerHandshake(
            responder,
            client.Id,
            _loggerFactory.CreateLogger<ServerHandshake>());

        var clientId = client.Id;
        var responderId = responder.Id;

        var clientHello = await SendAsync(clientId, responderId, clientRole.CreateClientHello(), ct);
        var serverHello = await SendAsync(
            responderId,
            clientId,
            serverRole.HandleClientHello(clientHello),
            ct);

        var clientKeyExchange = await clientRole.HandleServerHelloAsync(serverHello, ct);
        var deliveredKeyExchange = await SendAsync(clientId, responderId, clientKeyExchange, ct);
        serverRole.HandleClientKeyExchange(deliveredKeyExchange);

        var clientFinished = await SendAsync(clientId, responderId, clientRole.CreateFinished(), ct);
        var serverFinished = await SendAsync(
            responderId,
            clientId,
            serverRole.HandleClientFinished(clientFinished),
            ct);
        var clientSession = clientRole.HandleServerFinished(serverFinished);

        client.StoreSession(clientSession);
        responder.StoreSession(serverRole.Session);
        LogHandshakeComplete(clientId, responderId);
    }

    private async Task<TMessage> SendAsync<TMessage>(
        string from,
        string to,
        TMessage message,
        CancellationToken ct)
        where TMessage : TlsMessage
    {
        var delivered = await _network.SendAsync(
            from,
            to,
            TlsMessageSerializer.Serialize(message),
            typeof(TMessage).Name,
            ct);

        return TlsMessageSerializer.Deserialize<TMessage>(delivered);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[7] Handshake {Client} <-> {Server} complete; secure channel established")]
    private partial void LogHandshakeComplete(string client, string server);
}
