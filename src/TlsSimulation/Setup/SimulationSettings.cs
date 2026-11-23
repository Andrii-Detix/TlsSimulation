using System.ComponentModel.DataAnnotations;

namespace TlsSimulation.Setup;

public sealed class SimulationSettings
{
    public const string SectionName = "Simulation";

    [Range(16, 4096)]
    public int PacketSize { get; set; }

    [Range(0, 1000)]
    public int PacketDelayMilliseconds { get; set; }

    [MinLength(5)]
    public string[] Nodes { get; set; } = [];

    [MinLength(1)]
    public string[] Links { get; set; } = [];
}
