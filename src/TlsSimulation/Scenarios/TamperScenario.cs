using Microsoft.Extensions.Logging;
using TlsSimulation.Messaging;
using TlsSimulation.Nodes;
using TlsSimulation.Protocol;
using TlsSimulation.Setup;

namespace TlsSimulation.Scenarios;

public sealed partial class TamperScenario : IScenario
{
    private const string Text = "Transfer 100 credits to account 42";
    private const string AuthenticationReason = "authentication";
    private const string SequenceReason = "sequence";
    private const byte FlipMask = 0xFF;

    public string Name => "tamper";

    public string Description => "Tampered and replayed records rejected by the secure channel";

    public async Task RunAsync(SimulationEnvironment environment, CancellationToken ct)
    {
        var logger = environment.LoggerFactory.CreateLogger<TamperScenario>();
        var client = environment.Node(environment.Settings.Scenarios.DirectClient);
        var server = environment.Node(environment.Settings.Scenarios.DirectServer);

        await environment.Handshakes.EstablishAsync(client, server, ct);
        await RejectTamperedRecordAsync(environment, logger, client, server, ct);

        await environment.Handshakes.EstablishAsync(client, server, ct);
        await RejectReplayedRecordAsync(environment, logger, client, server, ct);
    }

    private static async Task RejectTamperedRecordAsync(
        SimulationEnvironment environment,
        ILogger logger,
        SimulatedNode client,
        SimulatedNode server,
        CancellationToken ct)
    {
        var sealedRecord = environment.Messenger.Seal(client, server.Id, new ChatMessage(Text));
        var tampered = sealedRecord with { Record = sealedRecord.Record with { Ciphertext = FlipFirstByte(sealedRecord.Record.Ciphertext) } };

        var failure = RequireRecordRejection(await TryDeliverAsync(environment, client, server, tampered, ct), AuthenticationReason);

        LogTamperRejected(logger, client.Id, server.Id, failure.Message);
    }

    private static async Task RejectReplayedRecordAsync(
        SimulationEnvironment environment,
        ILogger logger,
        SimulatedNode client,
        SimulatedNode server,
        CancellationToken ct)
    {
        var sealedRecord = environment.Messenger.Seal(client, server.Id, new ChatMessage(Text));

        var firstFailure = await TryDeliverAsync(environment, client, server, sealedRecord, ct);

        if (firstFailure is not null)
        {
            throw new TlsSimulationException(
                SimulationFailure.ScenarioFailed,
                $"The valid record from {client.Id} to {server.Id} was rejected: {firstFailure.Message}");
        }

        var failure = RequireRecordRejection(await TryDeliverAsync(environment, client, server, sealedRecord, ct), SequenceReason);

        LogReplayRejected(logger, client.Id, server.Id, failure.Message);
    }

    private static byte[] FlipFirstByte(byte[] ciphertext)
    {
        byte[] flipped = [.. ciphertext];
        flipped[0] ^= FlipMask;

        return flipped;
    }

    private static async Task<TlsSimulationException?> TryDeliverAsync(
        SimulationEnvironment environment,
        SimulatedNode client,
        SimulatedNode server,
        ApplicationData data,
        CancellationToken ct)
    {
        var delivered = await environment.Network.SendAsync(
            client.Id,
            server.Id,
            TlsMessageSerializer.Serialize(data),
            nameof(ApplicationData),
            ct);

        return TryOpen(environment, client, server, delivered);
    }

    private static TlsSimulationException? TryOpen(
        SimulationEnvironment environment,
        SimulatedNode client,
        SimulatedNode server,
        byte[] delivered)
    {
        try
        {
            environment.Messenger.Open(server, client.Id, delivered);

            return null;
        }
        catch (TlsSimulationException ex)
        {
            return ex;
        }
    }

    private static TlsSimulationException RequireRecordRejection(TlsSimulationException? failure, string expectedReason)
    {
        if (failure is null)
        {
            throw new TlsSimulationException(
                SimulationFailure.ScenarioFailed,
                $"A record was accepted although it had to be rejected ({expectedReason})");
        }

        if (failure.Failure != SimulationFailure.RecordRejected
            || !failure.Message.Contains(expectedReason, StringComparison.OrdinalIgnoreCase))
        {
            throw new TlsSimulationException(
                SimulationFailure.ScenarioFailed,
                $"A record failed with {failure.Failure} instead of a record rejection ({expectedReason}): {failure.Message}");
        }

        return failure;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Tampered record from {Client} rejected by {Server}: {Message}")]
    private static partial void LogTamperRejected(ILogger logger, string client, string server, string message);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Replayed record from {Client} rejected by {Server}: {Message}")]
    private static partial void LogReplayRejected(ILogger logger, string client, string server, string message);
}
