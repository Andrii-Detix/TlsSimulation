using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using TlsSimulation.Messaging;
using TlsSimulation.Nodes;
using TlsSimulation.Setup;

namespace TlsSimulation.FileTransfer;

public sealed partial class FileTransferService(
    SecureMessenger messenger,
    int chunkSize,
    string receivedFilesDirectory,
    ILogger<FileTransferService> logger)
{
    private readonly SecureMessenger _messenger = messenger;
    private readonly int _chunkSize = chunkSize;
    private readonly string _receivedFilesDirectory = receivedFilesDirectory;
    private readonly ILogger<FileTransferService> _logger = logger;

    public async Task<ReceivedFile> SendFileAsync(
        SimulatedNode from,
        SimulatedNode to,
        string sourcePath,
        CancellationToken ct)
    {
        var content = await File.ReadAllBytesAsync(sourcePath, ct);
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(content));
        var transferId = Guid.NewGuid();

        var start = new FileStart(transferId, Path.GetFileName(sourcePath), content.Length, sha256);
        var deliveredStart = await _messenger.SendAsync(from, to, start, ct);
        var incoming = new IncomingFile(ExpectFileStart(to, from, deliveredStart));

        var chunkCount = await SendChunksAsync(from, to, transferId, content, incoming, ct);

        var received = incoming.Complete();
        var path = Path.Combine(_receivedFilesDirectory, to.Id, incoming.SafeFileName);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, received, ct);

        LogFileReceived(to.Id, incoming.SafeFileName, received.Length, chunkCount);

        return new ReceivedFile(path, received.Length, sha256);
    }

    private async Task<int> SendChunksAsync(
        SimulatedNode from,
        SimulatedNode to,
        Guid transferId,
        byte[] content,
        IncomingFile incoming,
        CancellationToken ct)
    {
        var chunkCount = 0;

        for (var offset = 0; offset < content.Length; offset += _chunkSize)
        {
            var length = Math.Min(_chunkSize, content.Length - offset);
            var chunk = new FileChunk(transferId, chunkCount, content[offset..(offset + length)]);
            var deliveredChunk = await _messenger.SendAsync(from, to, chunk, ct);

            incoming.Append(ExpectFileChunk(to, from, deliveredChunk));
            chunkCount++;
        }

        return chunkCount;
    }

    private static FileStart ExpectFileStart(SimulatedNode receiver, SimulatedNode sender, AppMessage message)
    {
        return message as FileStart ?? throw CreateUnexpectedMessage(receiver, sender, "a file start");
    }

    private static FileChunk ExpectFileChunk(SimulatedNode receiver, SimulatedNode sender, AppMessage message)
    {
        return message as FileChunk ?? throw CreateUnexpectedMessage(receiver, sender, "a file chunk");
    }

    private static TlsSimulationException CreateUnexpectedMessage(
        SimulatedNode receiver,
        SimulatedNode sender,
        string expected)
    {
        return new TlsSimulationException(
            SimulationFailure.ProtocolViolation,
            $"{receiver.Id} received an unexpected message from {sender.Id} instead of {expected}");
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[file] {Receiver} received {FileName} ({Size} B in {Chunks} chunks), SHA-256 verified")]
    private partial void LogFileReceived(string receiver, string fileName, long size, int chunks);
}
