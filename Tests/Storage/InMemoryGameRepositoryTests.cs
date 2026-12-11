using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class InMemoryGameRepositoryTests
{
    [Fact]
    public void IndexTransactionRestoresMembershipAndOriginalReferences()
    {
        var repository = new InMemoryGameRepository();
        var original = new GameItem();
        var replacement = new GameItem();
        repository.Save("original", original);
        Assert.Throws<KeyNotFoundException>(() => repository.Update("missing", original));
        var snapshot = repository.CaptureIndex();
        Assert.Throws<InvalidOperationException>(() => repository.RunIndexTransaction(() =>
        {
            repository.Update("original", replacement);
            repository.Save("extra", replacement);
            throw new InvalidOperationException();
        }));
        Assert.Same(original, repository.Retrieve("original"));
        Assert.Throws<KeyNotFoundException>(() => repository.Retrieve("extra"));
        repository.RunIndexTransaction(() => repository.Update("original", replacement));
        Assert.Same(replacement, repository.Retrieve("original"));
        Assert.Same(original, snapshot["original"]);
    }

    [Fact]
    public void Save_ShouldStoreEntity_WhenValid()
    {
        var repository = new InMemoryGameRepository();
        var entity = new Mock<IGameItem>().Object;

        repository.Save("item-1", entity);

        Assert.Same(entity, repository.Retrieve("item-1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Save_ShouldThrowArgumentException_WhenIdIsEmptyOrWhitespace(string id)
    {
        var repository = new InMemoryGameRepository();
        var entity = new Mock<IGameItem>().Object;

        Assert.Throws<ArgumentException>(() => repository.Save(id, entity));
    }

    [Fact]
    public void Save_ShouldThrowArgumentNullException_WhenIdOrEntityIsNull()
    {
        var repository = new InMemoryGameRepository();
        var entity = new Mock<IGameItem>().Object;

        Assert.Throws<ArgumentNullException>(() => repository.Save(null!, entity));
        Assert.Throws<ArgumentNullException>(() => repository.Save("item-1", null!));
    }

    [Fact]
    public void Retrieve_ShouldThrowKeyNotFoundException_WhenIdNotFound()
    {
        var repository = new InMemoryGameRepository();

        Assert.Throws<KeyNotFoundException>(() => repository.Retrieve("missing"));
    }

    [Fact]
    public void Remove_ShouldRemoveEntity_WhenIdExists()
    {
        var repository = new InMemoryGameRepository();
        var entity = new Mock<IGameItem>().Object;
        repository.Save("item-1", entity);

        repository.Remove("item-1");

        Assert.Throws<KeyNotFoundException>(() => repository.Retrieve("item-1"));
        Assert.Equal("item-1", Assert.Throws<KeyNotFoundException>(() => repository.Remove("item-1")).Message);
    }
}
