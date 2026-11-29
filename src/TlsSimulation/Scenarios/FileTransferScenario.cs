using Microsoft.Extensions.Logging;
using TlsSimulation.Setup;

namespace TlsSimulation.Scenarios;

public sealed partial class FileTransferScenario : IScenario
{
    public string Name => "file";

    public string Description => "Transfer of the sample file over the secure channel with an integrity check";

    public async Task RunAsync(SimulationEnvironment environment, CancellationToken ct)
    {
        var logger = environment.LoggerFactory.CreateLogger<FileTransferScenario>();
        var client = environment.Node(environment.Settings.Scenarios.MeshClient);
        var server = environment.Node(environment.Settings.Scenarios.MeshServer);
        var sourcePath = Path.Combine(
            AppContext.BaseDirectory,
            environment.Settings.Scenarios.SampleFile);

        var received = await environment.Files.SendFileAsync(client, server, sourcePath, ct);

        LogFileStored(logger, received.Path, received.Sha256);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "File stored at {Path}, SHA-256 {Sha256}")]
    private static partial void LogFileStored(ILogger logger, string path, string sha256);
}
