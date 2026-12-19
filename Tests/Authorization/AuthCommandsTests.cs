using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class AuthCommandsTests
{
    [Fact]
    public void DecoratorRejectsNullArguments()
    {
        var context = CreateContext(new Mock<IAuthRepository>().Object, "1", "10", "Move");
        Assert.Throws<ArgumentNullException>("inner", () => new AuthorizedCommandDecorator(null!, context));
        Assert.Throws<ArgumentNullException>("context", () => new AuthorizedCommandDecorator(new EmptyCommand(), null!));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DecoratorChecksTrustedSubjectBeforeInvokingInnerCommand(bool allowed)
    {
        var calls = new List<string>();
        var repo = new Mock<IAuthRepository>(MockBehavior.Strict);
        repo.Setup(r => r.CheckPermission("1", "10", "Move")).Callback(() => calls.Add("acl")).Returns(allowed);
        ICommand command = new AuthorizedCommandDecorator(new ActionCommand(() => calls.Add("inner")),
            CreateContext(repo.Object, "1", "10", "Move"));
        if (allowed) command.Execute();
        else Assert.Throws<UnauthorizedAccessException>(command.Execute);
        Assert.Equal(allowed ? new[] { "acl", "inner" } : new[] { "acl" }, calls);
    }
    private static AuthTestContext CreateContext(IAuthRepository repo, string subject, string obj, string action)
        => new(repo, subject, obj, action);

    [Fact]
    public void Constructors_ShouldThrow_WhenContextIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckPermissionCommand(null!));
        Assert.Throws<ArgumentNullException>(() => new AddPermissionCommand(null!));
        Assert.Throws<ArgumentNullException>(() => new RemovePermissionCommand(null!));
    }

    [Fact]
    public void CheckPermission_PassesWhenAllowed_ThrowsWhenDenied()
    {
        var repoMock = new Mock<IAuthRepository>();
        repoMock.Setup(r => r.CheckPermission("1", "10", "Move")).Returns(true);
        repoMock.Setup(r => r.CheckPermission("1", "10", "Shoot")).Returns(false);

        var allowed = new CheckPermissionCommand(CreateContext(repoMock.Object, "1", "10", "Move"));
        var denied = new CheckPermissionCommand(CreateContext(repoMock.Object, "1", "10", "Shoot"));

        Assert.Null(Record.Exception(() => allowed.Execute()));
        Assert.Throws<UnauthorizedAccessException>(() => denied.Execute());
    }

    [Fact]
    public void AddPermission_InvokesRepository()
    {
        var repoMock = new Mock<IAuthRepository>();
        var cmd = new AddPermissionCommand(CreateContext(repoMock.Object, "1", "10", "Move"));

        cmd.Execute();

        repoMock.Verify(r => r.AddPermission("1", "10", "Move"), Times.Once);
    }

    [Fact]
    public void RemovePermission_InvokesRepositoryAndPropagatesKeyNotFound()
    {
        var repoMock = new Mock<IAuthRepository>();
        repoMock.Setup(r => r.RemovePermission("1", "10", "Move")).Throws<KeyNotFoundException>();
        var cmd = new RemovePermissionCommand(CreateContext(repoMock.Object, "1", "10", "Move"));

        Assert.Throws<KeyNotFoundException>(() => cmd.Execute());
    }
}
