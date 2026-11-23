using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CollisionFileCommandsTests
{
    [Fact]
    public void Constructors_ShouldThrow_WhenContextIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new ReadCollisionInfoFileCommand(null!));
        Assert.Throws<ArgumentNullException>(() => new WriteCollisionInfoFileCommand(null!));
    }

    [Fact]
    public void WriteAndRead_CollisionFile_SyncsCorrectly()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), $"SpaceBattle-collision-{Guid.NewGuid():N}");
        var tempFile = Path.Combine(tempDirectory, "collision.txt");
        try
        {
            Directory.CreateDirectory(tempDirectory);
            var states = new List<(int, int, int, int)> { (1, 2, 3, 4), (5, 6, 7, 8) };

            var writeCtx = new Mock<ICollisionFileWritable>();
            writeCtx.SetupGet(c => c.FilePath).Returns(tempFile);
            writeCtx.SetupGet(c => c.RelativeStates).Returns(states);

            new WriteCollisionInfoFileCommand(writeCtx.Object).Execute();

            IEnumerable<(int, int, int, int)>? loaded = null;
            var readCtx = new Mock<ICollisionFileReadable>();
            readCtx.SetupGet(c => c.FilePath).Returns(tempFile);
            readCtx.SetupSet(c => c.Quads = It.IsAny<IEnumerable<(int, int, int, int)>>())
                .Callback<IEnumerable<(int, int, int, int)>>(q => loaded = q);

            new ReadCollisionInfoFileCommand(readCtx.Object).Execute();

            Assert.NotNull(loaded);
            Assert.Equal(2, loaded.Count());
            Assert.Contains((1, 2, 3, 4), loaded);
            Assert.Contains((5, 6, 7, 8), loaded);
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public void ReadCollisionInfoFile_InvalidNumbers_ThrowsFormatException()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), $"SpaceBattle-collision-{Guid.NewGuid():N}");
        var tempFile = Path.Combine(tempDirectory, "collision_bad.txt");
        try
        {
            Directory.CreateDirectory(tempDirectory);
            File.WriteAllText(tempFile, "bad, data, here, bro");

            var readCtx = new Mock<ICollisionFileReadable>();
            readCtx.SetupGet(c => c.FilePath).Returns(tempFile);

            var cmd = new ReadCollisionInfoFileCommand(readCtx.Object);
            Assert.Throws<FormatException>(() => cmd.Execute());
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }
}
