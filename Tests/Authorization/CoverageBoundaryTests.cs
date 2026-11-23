using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CoverageBoundaryTests
{
    [Fact]
    public void StorageEntryRegistersBothDirectionsAndReplacesExistingTree()
    {
        Assert.Throws<ArgumentNullException>(() => new AddToStorageCommand(null!));
        var storage = new Dictionary<(string, string), CollisionTree>();
        var tree = new CollisionTree([(1, 2, 3, 4)]);
        var entry = new Mock<ICollisionStorageEntry>();
        entry.SetupGet(x => x.FirstForm).Returns("ship");
        entry.SetupGet(x => x.SecondForm).Returns("projectile");
        entry.SetupGet(x => x.Tree).Returns(tree);
        entry.SetupGet(x => x.Storage).Returns(storage);
        new AddToStorageCommand(entry.Object).Execute();
        new AddToStorageCommand(entry.Object).Execute();
        Assert.Equal(2, storage.Count);
        Assert.Same(tree, storage[("ship", "projectile")]);
        Assert.Same(tree, storage[("projectile", "ship")]);
    }

    [Fact]
    public void MissingPermissionAtEachLevelDoesNotChangeExistingRights()
    {
        var repo = new AuthTreeRepository();
        repo.AddPermission("user", "ship", "Move");
        repo.AddPermission("other", "ship", "Shoot");
        Assert.False(repo.CheckPermission("unknown", "ship", "Move"));
        Assert.False(repo.CheckPermission("user", "unknown", "Move"));
        Assert.Throws<KeyNotFoundException>(() => repo.RemovePermission("user", "unknown", "Move"));
        Assert.Throws<KeyNotFoundException>(() => repo.RemovePermission("user", "ship", "Shoot"));
        Assert.True(repo.CheckPermission("user", "ship", "Move"));
        repo.RemovePermission("user", "ship", "Move");
        Assert.True(repo.CheckPermission("other", "ship", "Shoot"));
    }
}