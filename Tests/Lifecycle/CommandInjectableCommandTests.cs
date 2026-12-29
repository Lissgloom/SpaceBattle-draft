using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CommandInjectableCommandTests
{
    [Fact]
    public void SelfInjectionPreservesPriorTarget()
    {
        var proxy = new CommandInjectableCommand();
        var prior = new Mock<ICommand>();
        proxy.Inject(prior.Object);
        Assert.Throws<ArgumentException>(() => proxy.Inject(proxy));
        proxy.Execute();
        prior.Verify(x => x.Execute(), Times.Once);
    }

    [Fact]
    public void Inject_ShouldThrow_WhenCommandIsNull()
    {
        var injectable = new CommandInjectableCommand();

        Assert.Throws<ArgumentNullException>(() => injectable.Inject(null!));
    }

    [Fact]
    public void Execute_ShouldRunInjectedCommand()
    {
        var injectable = new CommandInjectableCommand();
        var mockCommand = new Mock<ICommand>();

        injectable.Inject(mockCommand.Object);
        injectable.Execute();

        mockCommand.Verify(c => c.Execute(), Times.Once());
    }

    [Fact]
    public void Execute_ShouldRunReplacementCommand_AfterReInjection()
    {
        var injectable = new CommandInjectableCommand();
        var firstCommand = new Mock<ICommand>();
        var replacementCommand = new Mock<ICommand>();

        injectable.Inject(firstCommand.Object);
        injectable.Inject(replacementCommand.Object);
        injectable.Execute();

        firstCommand.Verify(c => c.Execute(), Times.Never());
        replacementCommand.Verify(c => c.Execute(), Times.Once());
    }

    [Fact]
    public void Execute_ShouldThrowInvalidOperationException_WhenNoCommandInjected()
    {
        var injectable = new CommandInjectableCommand();

        Assert.Throws<InvalidOperationException>(() => injectable.Execute());
    }
}
