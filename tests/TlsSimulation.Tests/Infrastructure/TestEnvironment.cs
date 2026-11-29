using Microsoft.Extensions.Logging.Abstractions;
using TlsSimulation.Setup;

namespace TlsSimulation.Tests.Infrastructure;

public sealed class TestEnvironment : IDisposable
{
    private const int PacketSize = 64;
    private const int FileChunkSize = 32;
    private const string CertificateAuthorityUrl = "http://localhost:5080";

    private readonly CertificateAuthorityFactory _factory;
    private readonly HttpClient _httpClient;

    private TestEnvironment(
        CertificateAuthorityFactory factory,
        HttpClient httpClient,
        SimulationEnvironment environment,
        string directoryPath)
    {
        _factory = factory;
        _httpClient = httpClient;
        Environment = environment;
        DirectoryPath = directoryPath;
    }

    public SimulationEnvironment Environment { get; }

    public string DirectoryPath { get; }

    public static async Task<TestEnvironment> CreateAsync(string[] nodes, string[] links, CancellationToken ct)
    {
        var factory = new CertificateAuthorityFactory();
        var httpClient = factory.CreateClient();
        var directoryPath = Directory.CreateTempSubdirectory().FullName;
        var settings = new SimulationSettings
        {
            CertificateAuthorityUrl = CertificateAuthorityUrl,
            PacketSize = PacketSize,
            PacketDelayMilliseconds = 0,
            FileChunkSize = FileChunkSize,
            ReceivedFilesDirectory = directoryPath,
            Nodes = nodes,
            Links = links,
            Scenarios = new ScenarioSettings
            {
                DirectClient = "A",
                DirectServer = "B",
                MeshClient = "A",
                MeshServer = "E",
                BroadcastOrigin = "A",
                Impostor = "F",
                SampleFile = "Samples/sample.txt",
            },
        };

        var environment = await CreateEnvironmentOrDisposeHostAsync(settings, factory, httpClient, ct);

        return new TestEnvironment(factory, httpClient, environment, directoryPath);
    }

    private static async Task<SimulationEnvironment> CreateEnvironmentOrDisposeHostAsync(
        SimulationSettings settings,
        CertificateAuthorityFactory factory,
        HttpClient httpClient,
        CancellationToken ct)
    {
        try
        {
            return await SimulationEnvironment.CreateAsync(settings, httpClient, NullLoggerFactory.Instance, factory.Clock, ct);
        }
        catch
        {
            httpClient.Dispose();
            factory.Dispose();
            Directory.Delete(settings.ReceivedFilesDirectory, recursive: true);
            throw;
        }
    }

    public void Dispose()
    {
        Environment.Dispose();
        _httpClient.Dispose();
        _factory.Dispose();
        Directory.Delete(DirectoryPath, recursive: true);
    }
}
