using System.ComponentModel.DataAnnotations;

namespace TlsSimulation.Setup;

public sealed class SimulationSettings
{
    public const string SectionName = "Simulation";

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
}
