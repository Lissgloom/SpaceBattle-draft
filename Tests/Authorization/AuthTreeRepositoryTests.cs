using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class AuthTreeRepositoryTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenTreeIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new AuthTreeRepository(null!));
    }

    [Fact]
    public void Repository_ShouldAddCheckRemoveAndCleanEmptyBranches()
    {
        var tree = new Dictionary<string, IDictionary<string, HashSet<string>>>();
        var repo = new AuthTreeRepository(tree);

        repo.AddPermission("1", "10", "Move");
        repo.AddPermission("1", "20", "Move");
        repo.AddPermission("1", "10", "Shoot");

        Assert.True(repo.CheckPermission("1", "10", "Move"));
        Assert.True(repo.CheckPermission("1", "20", "Move"));
        Assert.True(repo.CheckPermission("1", "10", "Shoot"));
        Assert.False(repo.CheckPermission("1", "10", "Fly"));

        repo.RemovePermission("1", "10", "Move");
        Assert.False(repo.CheckPermission("1", "10", "Move"));

        repo.RemovePermission("1", "10", "Shoot");
        Assert.False(repo.CheckPermission("1", "10", "Shoot"));
        Assert.True(repo.CheckPermission("1", "20", "Move"));

        repo.RemovePermission("1", "20", "Move");
        Assert.Empty(tree);
        Assert.False(repo.CheckPermission("1", "20", "Move"));
    }

    [Fact]
    public void ConstructorMakesDeepCopyOfIncomingRights()
    {
        var actions = new HashSet<string> { "Move" };
        var objects = new Dictionary<string, HashSet<string>> { ["item"] = actions };
        var tree = new Dictionary<string, IDictionary<string, HashSet<string>>> { ["user"] = objects };
        var repository = new AuthTreeRepository(tree);
        actions.Clear(); objects.Clear(); tree.Clear();
        Assert.True(repository.CheckPermission("user", "item", "Move"));
        repository.AddPermission("user", "item", "Shoot");
        Assert.Empty(tree);
        Assert.Empty(actions);
    }

    [Fact]
    public void RemovePermission_NonExistent_ThrowsKeyNotFoundException()
    {
        var repo = new AuthTreeRepository();

        Assert.Throws<KeyNotFoundException>(() => repo.RemovePermission("UserX", "ObjY", "Fly"));
    }

    [Theory]
    [InlineData("", "10", "Move")]
    [InlineData("1", " ", "Move")]
    [InlineData("1", "10", "")]
    public void Methods_ShouldThrowArgumentException_WhenAnyKeyIsEmptyOrWhitespace(
        string subjectId, string objectId, string action)
    {
        var repo = new AuthTreeRepository();

        Assert.Throws<ArgumentException>(() => repo.CheckPermission(subjectId, objectId, action));
        Assert.Throws<ArgumentException>(() => repo.AddPermission(subjectId, objectId, action));
        Assert.Throws<ArgumentException>(() => repo.RemovePermission(subjectId, objectId, action));
    }
}
