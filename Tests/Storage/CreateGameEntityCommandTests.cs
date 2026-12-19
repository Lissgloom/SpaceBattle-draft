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
        var repository = new InMemoryGameRepository();
        var entity = new Mock<IGameItem>().Object;
        var context = new Mock<IGameEntityCreate>();
        context.SetupGet(c => c.Repository).Returns(repository);
        context.SetupProperty(c => c.EntityId, string.Empty);
        context.SetupGet(c => c.Entity).Returns(entity);

        var command = new CreateGameEntityCommand(context.Object);
        command.Execute();

        Assert.False(string.IsNullOrWhiteSpace(context.Object.EntityId));
        Assert.Same(entity, repository.Retrieve(context.Object.EntityId));
    }

    [Fact]
    public void Execute_ShouldNotOverwriteId_WhenIdAlreadyExists()
    {
        var repository = new InMemoryGameRepository();
        var entity = new Mock<IGameItem>().Object;
        var context = new Mock<IGameEntityCreate>();
        context.SetupGet(c => c.Repository).Returns(repository);
        context.SetupProperty(c => c.EntityId, "123");
        context.SetupGet(c => c.Entity).Returns(entity);

        var command = new CreateGameEntityCommand(context.Object);
        command.Execute();

        Assert.Equal("123", context.Object.EntityId);
        Assert.Same(entity, repository.Retrieve("123"));
        Assert.Throws<ArgumentException>(command.Execute);
        Assert.Same(entity, repository.Retrieve("123"));
    }

    [Fact]
    public void Execute_ShouldPropagateException_WhenRepositoryThrows()
    {
        var mockRepo = new Mock<IGameRepository>();
        var error = new InvalidOperationException("Repository refused publication.");
        mockRepo.Setup(r => r.SaveAndPublish(It.IsAny<string>(), It.IsAny<IGameItem>(), It.IsAny<Action>())).Throws(error);

        var context = new Mock<IGameEntityCreate>();
        context.SetupGet(c => c.Repository).Returns(mockRepo.Object);
        context.SetupProperty(c => c.EntityId, "dup");
        context.SetupGet(c => c.Entity).Returns(new Mock<IGameItem>().Object);

        var command = new CreateGameEntityCommand(context.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(command.Execute));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedIdPublicationRemovesSavedEntityAndRestoresPreviousId(bool writesBeforeThrowing)
    {
        var repository = new InMemoryGameRepository();
        var context = new Mock<IGameEntityCreate>();
        var id = string.Empty;
        string? attempted = null;
        var error = new InvalidOperationException("Publication failed");
        context.SetupGet(c => c.Repository).Returns(repository);
        context.SetupGet(c => c.Entity).Returns(new GameItem());
        context.SetupGet(c => c.EntityId).Returns(() => id);
        context.SetupSet(c => c.EntityId = It.IsAny<string>()).Callback<string>(value =>
        {
            if (value.Length == 0) { id = value; return; }
            attempted = value;
            if (writesBeforeThrowing) id = value;
            throw error;
        });
        Assert.Same(error, Assert.Throws<InvalidOperationException>(new CreateGameEntityCommand(context.Object).Execute));
        Assert.NotNull(attempted);
        Assert.Empty(id);
        Assert.Throws<KeyNotFoundException>(() => repository.Retrieve(attempted));
    }
}
