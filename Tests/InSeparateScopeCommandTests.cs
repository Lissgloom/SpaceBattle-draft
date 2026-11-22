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
        var scope = Ioc.Resolve<object>("IoC.Scope.Create");

        Assert.Throws<ArgumentNullException>(() => new InSeparateScopeCommand(null!, scope, Ioc));
        Assert.Throws<ArgumentNullException>(() => new InSeparateScopeCommand(cmd, null!, Ioc));
    }

    [Fact]
    public void Execute_SwitchesToTargetScope_AndRestoresPreviousScope()
    {
        var parentScope = Ioc.Resolve<object>("IoC.Scope.Current");
        var childScope = Ioc.Resolve<object>("IoC.Scope.Create");
        object? observedScope = null;

        var innerCmd = new Mock<SpaceBattle.Lib.ICommand>();
        innerCmd.Setup(c => c.Execute())
            .Callback(() => observedScope = Ioc.Resolve<object>("IoC.Scope.Current"));

        new InSeparateScopeCommand(innerCmd.Object, childScope, Ioc).Execute();

        Assert.Same(childScope, observedScope);
        Assert.Same(parentScope, Ioc.Resolve<object>("IoC.Scope.Current"));
    }

    [Fact]
    public void Execute_RestoresPreviousScope_EvenWhenInnerCommandThrows()
    {
        var parentScope = Ioc.Resolve<object>("IoC.Scope.Current");
        var childScope = Ioc.Resolve<object>("IoC.Scope.Create");

        var innerCmd = new Mock<SpaceBattle.Lib.ICommand>();
        innerCmd.Setup(c => c.Execute()).Throws<InvalidOperationException>();

        Assert.Throws<InvalidOperationException>(
            () => new InSeparateScopeCommand(innerCmd.Object, childScope, Ioc).Execute());

        Assert.Same(parentScope, Ioc.Resolve<object>("IoC.Scope.Current"));
    }
}
