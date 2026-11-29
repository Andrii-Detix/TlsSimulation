using System.Security.Cryptography;
using TlsSimulation.Messaging;
using TlsSimulation.Setup;

namespace TlsSimulation.FileTransfer;

public sealed class IncomingFile(FileStart start)
{
    private readonly FileStart _start = start;
    private readonly List<byte> _data = [];
    private int _nextIndex;

    public string SafeFileName { get; } = ReduceFileName(start.FileName);

    public void Append(FileChunk chunk)
    {
        if (chunk.TransferId != _start.TransferId)
        {
            throw CreateFailure("Chunk belongs to a different transfer");
        }

        if (chunk.Index != _nextIndex)
        {
            throw CreateFailure("Chunk index is out of order");
        }

        _data.AddRange(chunk.Data);
        _nextIndex++;
    }

    public byte[] Complete()
    {
        byte[] content = [.. _data];

        if (content.Length != _start.Size)
        {
            throw CreateFailure("File size does not match the announced size");
        }

        var actualHash = Convert.ToHexStringLower(SHA256.HashData(content));

        if (!string.Equals(actualHash, _start.Sha256, StringComparison.Ordinal))
        {
            throw CreateFailure("File hash does not match the announced hash");
        }

        return content;
    }

    private static string ReduceFileName(string fileName)
    {
        var safeFileName = Path.GetFileName(fileName);

        return string.IsNullOrEmpty(safeFileName)
            ? throw CreateFailure("File name is empty")
            : safeFileName;
    }

    private static TlsSimulationException CreateFailure(string message)
    {
        return new TlsSimulationException(SimulationFailure.FileIntegrityFailed, message);
    }
}
