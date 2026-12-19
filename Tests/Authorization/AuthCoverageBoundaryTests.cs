using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class AuthCoverageBoundaryTests
{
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