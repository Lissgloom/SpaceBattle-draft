using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class GameBuilderStoreTests
{
    [Fact]
    public void RemoveDeletesOnlySelectedEntityAndMissingIdIsNoOp()
    {
        var repository = new InMemorySessionEntityStore();
        var retained = new GameItem();
        repository.Save("remove", new GameItem());
        repository.Save("retain", retained);
        repository.Remove("remove");
        repository.Remove("missing");
        Assert.Throws<KeyNotFoundException>(() => repository.Retrieve("remove"));
        Assert.Same(retained, repository.Retrieve("retain"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void RemoveRejectsInvalidIdWithoutChangingRepository(string id)
    {
        var repository = new InMemorySessionEntityStore();
        var item = new GameItem();
        repository.Save("id", item);
        Assert.Throws<ArgumentException>(() => repository.Remove(id));
        Assert.Same(item, repository.Retrieve("id"));
    }
}