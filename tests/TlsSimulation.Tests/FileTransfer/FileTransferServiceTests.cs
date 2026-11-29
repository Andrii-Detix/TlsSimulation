using TlsSimulation.Messaging;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.FileTransfer;

public sealed class FileTransferServiceTests
{
    private static readonly string[] Nodes = ["A", "B", "C", "D", "E", "F"];
    private static readonly string[] Links = ["A-B", "B-C", "C-D", "D-E", "B-F", "F-E"];

    [Fact]
    public async Task SendFileAsync_WithFileOfTwoChunksAndOneByte_DeliversIdenticalFileInThreeChunks()
    {
        // Arrange
        using var testEnvironment = await TestEnvironment.CreateAsync(Nodes, Links, TestContext.Current.CancellationToken);
        var environment = testEnvironment.Environment;
        var sut = environment.Files;
        var sender = environment.Node("A");
        var receiver = environment.Node("E");
        var content = new byte[(2 * environment.Settings.FileChunkSize) + 1];
        new Random(42).NextBytes(content);
        var sourcePath = Path.Combine(testEnvironment.DirectoryPath, "source.txt");
        await File.WriteAllBytesAsync(sourcePath, content, TestContext.Current.CancellationToken);

        // Act
        var actual = await sut.SendFileAsync(sender, receiver, sourcePath, TestContext.Current.CancellationToken);

        // Assert
        var expectedPath = Path.Combine(environment.Settings.ReceivedFilesDirectory, "E", "source.txt");
        Assert.Equal(expectedPath, actual.Path);
        Assert.Equal(content.Length, actual.Size);
        Assert.Equal(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(content)), actual.Sha256);
        Assert.Equal(content, await File.ReadAllBytesAsync(expectedPath, TestContext.Current.CancellationToken));

        var nextRecord = environment.Messenger.Seal(sender, "E", new ChatMessage("next"));
        Assert.Equal(5, nextRecord.Record.Sequence);
    }
}
