using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class DeleteGameEntityCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenContextIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new DeleteGameEntityCommand(null!));
    }

    [Fact]
    public void Execute_ShouldCallRemoveOnRepository()
    {
        var mockRepo = new Mock<IGameRepository>();
        var context = new Mock<IGameEntityDelete>();
        context.SetupGet(c => c.Repository).Returns(mockRepo.Object);
        context.SetupGet(c => c.EntityId).Returns("item-1");

        var command = new DeleteGameEntityCommand(context.Object);
        command.Execute();

        mockRepo.Verify(r => r.Remove("item-1"), Times.Once);
    }

    [Fact]
    public void Execute_ShouldPropagateException_WhenRepositoryThrows()
    {
        var mockRepo = new Mock<IGameRepository>();
        mockRepo.Setup(r => r.Remove(It.IsAny<string>())).Throws<Exception>();

        var context = new Mock<IGameEntityDelete>();
        context.SetupGet(c => c.Repository).Returns(mockRepo.Object);
        context.SetupGet(c => c.EntityId).Returns("item-1");

        var command = new DeleteGameEntityCommand(context.Object);

        Assert.Throws<Exception>(() => command.Execute());
    }
}
