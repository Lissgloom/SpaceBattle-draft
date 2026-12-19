using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class MacroCommandTests
{
    [Fact]
    public void ExecuteUsesOriginalSequenceAfterCallerMutatesList()
    {
        var ran = false;
        var source = new List<ICommand> { new ActionCommand(() => ran = true) };
        var macro = new MacroCommand(source);
        source.Clear();
        source.Add(new ActionCommand(() => throw new InvalidOperationException()));

        macro.Execute();

        Assert.True(ran);
    }

    [Fact]
    public void ConstructorRejectsNullElementWithoutExecutingEarlierCommands()
    {
        var ran = false;
        Assert.Throws<ArgumentException>("commands", () =>
            new MacroCommand([new ActionCommand(() => ran = true), null!]));
        Assert.False(ran);
    }

    [Fact]
    public void Execute_RunsAllCommandsInOrder()
    {
        var order = new List<int>();
        var cmd1 = new Mock<ICommand>();
        var cmd2 = new Mock<ICommand>();
        var cmd3 = new Mock<ICommand>();

        cmd1.Setup(c => c.Execute()).Callback(() => order.Add(1));
        cmd2.Setup(c => c.Execute()).Callback(() => order.Add(2));
        cmd3.Setup(c => c.Execute()).Callback(() => order.Add(3));

        var macroCmd = new MacroCommand([cmd1.Object, cmd2.Object, cmd3.Object]);
        macroCmd.Execute();

        Assert.Equal([1, 2, 3], order);
    }

    [Fact]
    public void Execute_StopsAndPropagatesException_WhenAnyCommandThrows()
    {
        var cmd1 = new Mock<ICommand>();
        var cmd2 = new Mock<ICommand>();
        cmd2.Setup(c => c.Execute()).Throws<InvalidOperationException>();
        var cmd3 = new Mock<ICommand>();

        var macroCmd = new MacroCommand([cmd1.Object, cmd2.Object, cmd3.Object]);

        Assert.Throws<InvalidOperationException>(() => macroCmd.Execute());

        cmd1.Verify(c => c.Execute(), Times.Once());
        cmd2.Verify(c => c.Execute(), Times.Once());
        cmd3.Verify(c => c.Execute(), Times.Never());
    }

    [Fact]
    public void Execute_EmptyCollection_DoesNotThrow()
    {
        var macroCmd = new MacroCommand([]);

        var exception = Record.Exception(() => macroCmd.Execute());

        Assert.Null(exception);
    }
}
