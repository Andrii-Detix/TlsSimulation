using Microsoft.Extensions.Logging.Abstractions;
using TlsSimulation.Setup;

namespace TlsSimulation.Tests.Infrastructure;

public sealed class TestEnvironment : IDisposable
{
    private const int PacketSize = 64;

    private readonly CertificateAuthorityFactory _factory;
    private readonly HttpClient _httpClient;

    private TestEnvironment(CertificateAuthorityFactory factory, HttpClient httpClient, SimulationEnvironment environment)
    {
        _factory = factory;
        _httpClient = httpClient;
        Environment = environment;
    }

    public SimulationEnvironment Environment { get; }

    public static async Task<TestEnvironment> CreateAsync(string[] nodes, string[] links, CancellationToken ct)
    {
        var factory = new CertificateAuthorityFactory();
        var httpClient = factory.CreateClient();
        var settings = new SimulationSettings
        {
            PacketSize = PacketSize,
            PacketDelayMilliseconds = 0,
            Nodes = nodes,
            Links = links,
        };

        var environment = await CreateEnvironmentOrDisposeHostAsync(settings, factory, httpClient, ct);

        return new TestEnvironment(factory, httpClient, environment);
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
            throw;
        }
    }

    public void Dispose()
    {
        Environment.Dispose();
        _httpClient.Dispose();
        _factory.Dispose();
    }
}
