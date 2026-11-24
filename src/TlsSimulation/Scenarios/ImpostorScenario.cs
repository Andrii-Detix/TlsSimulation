using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using TlsSimulation.CertificateAuthority.Contracts;
using TlsSimulation.Crypto;
using TlsSimulation.Nodes;
using TlsSimulation.Pki;
using TlsSimulation.Setup;

namespace TlsSimulation.Scenarios;

public sealed partial class ImpostorScenario : IScenario
{
    public string Name => "impostor";

    public string Description => "Impersonation attempts rejected by the certificate check at the CA";

    public async Task RunAsync(SimulationEnvironment environment, CancellationToken ct)
    {
        var logger = environment.LoggerFactory.CreateLogger<ImpostorScenario>();
        var scenarios = environment.Settings.Scenarios;
        var client = environment.Node(scenarios.MeshClient);
        var impostor = environment.Node(scenarios.Impostor);

        await ExpectRejectionAsync(environment, logger, client, impostor, scenarios.MeshServer, ValidationReasons.SubjectMismatch, ct);

        using var attacker = CreateAttacker(scenarios.Impostor, scenarios.MeshServer);
        await ExpectRejectionAsync(environment, logger, client, attacker, scenarios.MeshServer, ValidationReasons.UntrustedIssuer, ct);
    }

    private static SimulatedNode CreateAttacker(string attackerId, string claimedNodeId)
    {
        var key = RSA.Create(TlsConstants.RsaKeySize);

        try
        {
            return new SimulatedNode(attackerId, key, SelfSignedCertificate.CreatePem(claimedNodeId, key));
        }
        catch
        {
            key.Dispose();
            throw;
        }
    }

    private static async Task<TlsSimulationException?> TryHandshakeAsync(
        SimulationEnvironment environment,
        SimulatedNode client,
        SimulatedNode responder,
        string expectedServerId,
        CancellationToken ct)
    {
        try
        {
            await environment.Handshakes.EstablishAsync(client, responder, expectedServerId, ct);

            return null;
        }
        catch (TlsSimulationException ex)
        {
            return ex;
        }
    }

    private static async Task ExpectRejectionAsync(
        SimulationEnvironment environment,
        ILogger logger,
        SimulatedNode client,
        SimulatedNode responder,
        string expectedServerId,
        string expectedReason,
        CancellationToken ct)
    {
        var failure = await TryHandshakeAsync(environment, client, responder, expectedServerId, ct)
            ?? throw new TlsSimulationException(
                SimulationFailure.ScenarioFailed,
                $"The handshake of {client.Id} with {responder.Id} posing as {expectedServerId} succeeded although it had to be rejected");

        if (failure.Failure != SimulationFailure.CertificateRejected
            || !failure.Message.Contains(expectedReason, StringComparison.Ordinal))
        {
            throw new TlsSimulationException(
                SimulationFailure.ScenarioFailed,
                $"The handshake of {client.Id} with {responder.Id} posing as {expectedServerId} failed with {failure.Failure} instead of a certificate rejection ({expectedReason}): {failure.Message}");
        }

        LogImpostorRejected(logger, client.Id, responder.Id, expectedServerId, failure.Message);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "{Client} rejected {Impostor} posing as {Server}: {Message}")]
    private static partial void LogImpostorRejected(ILogger logger, string client, string impostor, string server, string message);
}
