using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterAuthDependenciesCommandTests : IocFixture
{
    [Fact]
    public void Constructor_ShouldThrow_WhenRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new RegisterAuthDependenciesCommand(null!));
    }

    [Fact]
    public void Execute_RegistersRepositoryAndAuthCommands()
    {
        var repoMock = new Mock<IAuthRepository>();
        repoMock.Setup(r => r.CheckPermission("1", "10", "Move")).Returns(false);

        var ctx = new AuthTestContext(repoMock.Object, "1", "10", "Move");
        foreach (var key in new[] { "Adapters.IPermissionCheckContext", "Adapters.IPermissionAddContext", "Adapters.IPermissionRemoveContext" })
            IoC.Resolve<ICommand>("IoC.Register", key, _ => ctx).Execute();

        new RegisterAuthDependenciesCommand(repoMock.Object).Execute();

        Assert.Same(repoMock.Object, IoC.Resolve<IAuthRepository>("Authorization.Repository"));

        var checkCmd = IoC.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Check", "1", "10", "Move");
        var addCmd = IoC.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Add", "1", "10", "Move");
        var removeCmd = IoC.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Remove", "1", "10", "Move");

        Assert.IsType<CheckPermissionCommand>(checkCmd);
        Assert.IsType<AddPermissionCommand>(addCmd);
        Assert.IsType<RemovePermissionCommand>(removeCmd);
        Assert.Throws<UnauthorizedAccessException>(() => checkCmd.Execute());
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrAdapterUnregistered()
    {
        var repoMock = new Mock<IAuthRepository>();
        new RegisterAuthDependenciesCommand(repoMock.Object).Execute();

        Assert.Throws<ArgumentException>(() => IoC.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Check"));
        Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Authorization.Check", "1")).ParamName);
        var missing = Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Authorization.Check", "1", "10", "Move"));
        Assert.Contains("Adapters.IPermissionCheckContext", missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidArgumentsNeverResolveAdaptersAndFrozenScopePublishesNothing()
    {
        var registration = new RegisterAuthDependenciesCommand(new AuthTreeRepository());
        registration.Execute();
        foreach (var key in new[] { "Authorization.Check", "Authorization.Add", "Authorization.Remove" })
            foreach (var args in new object[][] { [null!, "10", "Move"], [" ", "10", "Move"], ["1", " ", "Move"], ["1", "10", " "], ["1", "10", "Move", 4] })
                Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, args)).ParamName);
        Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<IAuthRepository>("Authorization.Repository", 1)).ParamName);
        var frozen = IoC.Resolve<Scope>("Scopes.New");
        frozen.Freeze();
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Throws<InvalidOperationException>(registration.Execute);
            Assert.False(frozen.ContainsLocalKey("Authorization.Repository"));
        }), frozen).Execute();
    }
}
