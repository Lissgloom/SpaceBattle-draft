using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterAuthDependenciesCommandTests : IocFixture
{
    [Fact]
    public void Constructor_ShouldThrow_WhenRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new RegisterAuthDependenciesCommand(null!, Ioc));
    }

    [Fact]
    public void Execute_RegistersRepositoryAndAuthCommands()
    {
        var repoMock = new Mock<IAuthRepository>();
        repoMock.Setup(r => r.CheckPermission("1", "10", "Move")).Returns(false);

        var ctxMock = new Mock<IAuthorizable>();
        ctxMock.SetupGet(c => c.Repository).Returns(repoMock.Object);
        ctxMock.SetupGet(c => c.SubjectId).Returns("1");
        ctxMock.SetupGet(c => c.ObjectId).Returns("10");
        ctxMock.SetupGet(c => c.Action).Returns("Move");

        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Adapters.IAuthorizable",
            (object[] _) => ctxMock.Object).Execute();

        new RegisterAuthDependenciesCommand(repoMock.Object, Ioc).Execute();

        Assert.Same(repoMock.Object, Ioc.Resolve<IAuthRepository>("Authorization.Repository"));

        var checkCmd = Ioc.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Check", "1", "10", "Move");
        var addCmd = Ioc.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Add", "1", "10", "Move");
        var removeCmd = Ioc.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Remove", "1", "10", "Move");

        Assert.IsType<CheckPermissionCommand>(checkCmd);
        Assert.IsType<AddPermissionCommand>(addCmd);
        Assert.IsType<RemovePermissionCommand>(removeCmd);
        Assert.Throws<UnauthorizedAccessException>(() => checkCmd.Execute());
    }

    [Fact]
    public void ResolvedStrategy_ShouldThrow_WhenArgsMissingOrAdapterUnregistered()
    {
        var repoMock = new Mock<IAuthRepository>();
        new RegisterAuthDependenciesCommand(repoMock.Object, Ioc).Execute();

        Assert.Throws<ArgumentException>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Check"));
        Assert.ThrowsAny<Exception>(() => Ioc.Resolve<SpaceBattle.Lib.ICommand>("Authorization.Check", "1"));
    }
}
