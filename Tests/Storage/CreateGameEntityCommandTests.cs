using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CreateGameEntityCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenContextIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CreateGameEntityCommand(null!));
    }

    [Fact]
    public void Execute_ShouldGenerateId_WhenIdIsMissing()
    {
        var mockRepo = new Mock<IGameRepository>();
        var entity = new Mock<IGameItem>().Object;
        var context = new Mock<IGameEntityCreate>();
        context.SetupGet(c => c.Repository).Returns(mockRepo.Object);
        context.SetupProperty(c => c.EntityId, string.Empty);
        context.SetupGet(c => c.Entity).Returns(entity);

        var command = new CreateGameEntityCommand(context.Object);
        command.Execute();

        Assert.False(string.IsNullOrWhiteSpace(context.Object.EntityId));
        mockRepo.Verify(r => r.Save(context.Object.EntityId, entity), Times.Once);
    }

    [Fact]
    public void Execute_ShouldNotOverwriteId_WhenIdAlreadyExists()
    {
        var mockRepo = new Mock<IGameRepository>();
        var entity = new Mock<IGameItem>().Object;
        var context = new Mock<IGameEntityCreate>();
        context.SetupGet(c => c.Repository).Returns(mockRepo.Object);
        context.SetupProperty(c => c.EntityId, "123");
        context.SetupGet(c => c.Entity).Returns(entity);

        var command = new CreateGameEntityCommand(context.Object);
        command.Execute();

        Assert.Equal("123", context.Object.EntityId);
        mockRepo.Verify(r => r.Save("123", entity), Times.Once);
    }

    [Fact]
    public void Execute_ShouldPropagateException_WhenRepositoryThrows()
    {
        var mockRepo = new Mock<IGameRepository>();
        mockRepo.Setup(r => r.Save(It.IsAny<string>(), It.IsAny<IGameItem>())).Throws<Exception>();

        var context = new Mock<IGameEntityCreate>();
        context.SetupGet(c => c.Repository).Returns(mockRepo.Object);
        context.SetupProperty(c => c.EntityId, "dup");
        context.SetupGet(c => c.Entity).Returns(new Mock<IGameItem>().Object);

        var command = new CreateGameEntityCommand(context.Object);

        Assert.Throws<Exception>(() => command.Execute());
    }
}
