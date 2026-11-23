using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class InSeparateScopeCommandTests : IocFixture
{
    [Fact]
    public void Constructor_ShouldThrow_WhenArgumentsAreNull()
    {
        var cmd = new Mock<SpaceBattle.Lib.ICommand>().Object;
        var scope = IoC.Resolve<object>("Scopes.New");

        Assert.Throws<ArgumentNullException>(() => new InSeparateScopeCommand(null!, scope));
        Assert.Throws<ArgumentNullException>(() => new InSeparateScopeCommand(cmd, null!));
    }

    [Fact]
    public void Execute_SwitchesToTargetScope_AndRestoresPreviousScope()
    {
        var parentScope = IoC.Resolve<object>("Scopes.Current");
        var childScope = IoC.Resolve<object>("Scopes.New");
        object? observedScope = null;

        var innerCmd = new Mock<SpaceBattle.Lib.ICommand>();
        innerCmd.Setup(c => c.Execute())
            .Callback(() => observedScope = IoC.Resolve<object>("Scopes.Current"));

        new InSeparateScopeCommand(innerCmd.Object, childScope).Execute();

        Assert.Same(childScope, observedScope);
        Assert.Same(parentScope, IoC.Resolve<object>("Scopes.Current"));
    }

    [Fact]
    public void Execute_RestoresPreviousScope_EvenWhenInnerCommandThrows()
    {
        var parentScope = IoC.Resolve<object>("Scopes.Current");
        var childScope = IoC.Resolve<object>("Scopes.New");

        var innerCmd = new Mock<SpaceBattle.Lib.ICommand>();
        innerCmd.Setup(c => c.Execute()).Throws<InvalidOperationException>();

        Assert.Throws<InvalidOperationException>(
            () => new InSeparateScopeCommand(innerCmd.Object, childScope).Execute());

        Assert.Same(parentScope, IoC.Resolve<object>("Scopes.Current"));
    }
}
