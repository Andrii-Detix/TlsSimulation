using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using TlsSimulation.Network;

namespace TlsSimulation.Setup;

public sealed class SimulationSettings
{
    public const string SectionName = "Simulation";

    [Required]
    [Url]
    public string CertificateAuthorityUrl { get; set; } = string.Empty;

    [Range(16, 4096)]
    public int PacketSize { get; set; }

    [Range(0, 1000)]
    public int PacketDelayMilliseconds { get; set; }

    [Range(16, 65536)]
    public int FileChunkSize { get; set; }

    [Required]
    public string ReceivedFilesDirectory { get; set; } = string.Empty;

    [MinLength(5)]
    public string[] Nodes { get; set; } = [];

    [MinLength(1)]
    public string[] Links { get; set; } = [];

    [Required]
    public ScenarioSettings Scenarios { get; set; } = new();

    public static SimulationSettings Load(IConfiguration configuration)
    {
        var settings = configuration.GetSection(SectionName).Get<SimulationSettings>()
            ?? throw new TlsSimulationException(
                SimulationFailure.InvalidConfiguration,
                $"Configuration section {SectionName} is missing");

        RequireValidAnnotations(settings);

        var topology = Topology.Parse(settings.Nodes, settings.Links);
        settings.Scenarios.Validate(topology);

        return settings;
    }

    private static void RequireValidAnnotations(SimulationSettings settings)
    {
        string[] messages = [.. CollectMessages(settings), .. CollectMessages(settings.Scenarios)];

        if (messages.Length > 0)
        {
            throw new TlsSimulationException(
                SimulationFailure.InvalidConfiguration,
                $"Invalid configuration: {string.Join(" ", messages)}");
        }
    }

    private static IEnumerable<string> CollectMessages(object instance)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(
            instance,
            new ValidationContext(instance),
            results,
            validateAllProperties: true);

        return results.Select(result => result.ErrorMessage ?? "The configuration is invalid.");
    }
}
