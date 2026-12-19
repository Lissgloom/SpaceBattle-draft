using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CollisionFileCommandsTests
{
    [Fact]
    public void FailedSourceEnumerationLeavesExistingFileUnchanged()
    {
        var path = Path.GetTempFileName();
        var error = new InvalidOperationException("Enumeration failed.");
        try
        {
            File.WriteAllText(path, "original");
            var context = new Mock<ICollisionFileWritable>();
            context.SetupGet(x => x.FilePath).Returns(path);
            context.SetupGet(x => x.RelativeStates).Returns(States());
            Assert.Same(error, Assert.Throws<InvalidOperationException>(new WriteCollisionInfoFileCommand(context.Object).Execute));
            Assert.Equal("original", File.ReadAllText(path));
        }
        finally { File.Delete(path); }

        IEnumerable<(int, int, int, int)> States()
        {
            yield return (1, 2, 3, 4);
            throw error;
        }
    }
    [Fact]
    public void Constructors_ShouldThrow_WhenContextIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new ReadCollisionInfoFileCommand(null!));
        Assert.Throws<ArgumentNullException>(() => new WriteCollisionInfoFileCommand(null!));
    }

    [Fact]
    public void WriteAndRead_CollisionFile_SyncsCorrectly()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"collision_{Guid.NewGuid()}.txt");
        try
        {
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
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void ReadCollisionInfoFile_InvalidNumbers_ThrowsFormatException()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"collision_bad_{Guid.NewGuid()}.txt");
        try
        {
            File.WriteAllText(tempFile, "bad, data, here, bro");

            var readCtx = new Mock<ICollisionFileReadable>();
            readCtx.SetupGet(c => c.FilePath).Returns(tempFile);

            var cmd = new ReadCollisionInfoFileCommand(readCtx.Object);
            Assert.Throws<FormatException>(() => cmd.Execute());
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }
}
