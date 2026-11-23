using System.Security.Cryptography;
using TlsSimulation.FileTransfer;
using TlsSimulation.Messaging;
using TlsSimulation.Setup;

namespace TlsSimulation.Tests.FileTransfer;

public sealed class IncomingFileTests
{
    private static readonly byte[] Content = "hello file"u8.ToArray();

    [Theory]
    [InlineData(0, true, 0, false)]
    [InlineData(0, true, 1, true)]
    [InlineData(1, true, 0, true)]
    [InlineData(0, false, 0, true)]
    public void Complete_WhenFileIsInconsistent_ThrowsFileIntegrityFailed(int chunkIndex, bool sameTransferId, long sizeOffset, bool correctHash)
    {
        // Arrange
        var transferId = Guid.NewGuid();
        var hash = correctHash ? Convert.ToHexStringLower(SHA256.HashData(Content)) : new string('0', 64);
        var sut = new IncomingFile(new FileStart(transferId, "x.txt", Content.Length + sizeOffset, hash));
        var chunk = new FileChunk(sameTransferId ? transferId : Guid.NewGuid(), chunkIndex, Content);

        // Act
        var ex = Assert.Throws<TlsSimulationException>(() =>
        {
            sut.Append(chunk);
            sut.Complete();
        });

        // Assert
        Assert.Equal(SimulationFailure.FileIntegrityFailed, ex.Failure);
    }

    [Fact]
    public void SafeFileName_WhenNameHasDirectoryParts_ReturnsFileNameOnly()
    {
        // Arrange
        var start = new FileStart(Guid.NewGuid(), "../../x.txt", Content.Length, Convert.ToHexStringLower(SHA256.HashData(Content)));

        // Act
        var sut = new IncomingFile(start);

        // Assert
        Assert.Equal("x.txt", sut.SafeFileName);
    }
}
