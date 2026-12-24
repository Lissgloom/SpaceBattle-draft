using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class GameLoopBoundaryTests : IocFixture
{
    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void InfrastructureFailuresAreHandledOnceAndStop(int stage)
    {
        var loop = new Mock<IGameLoop>();
        var handler = new Mock<ICommand>();
        loop.Setup(x => x.CanProceed()).Returns(true);
        if (stage == 0) loop.Setup(x => x.CanProceed()).Throws<InvalidOperationException>();
        if (stage == 1) loop.Setup(x => x.FetchNext()).Throws<InvalidOperationException>();
        loop.Setup(x => x.HandleError(null, It.IsAny<Exception>())).Returns(handler.Object);
        new GameLoopCommand(loop.Object).Execute();
        handler.Verify(x => x.Execute(), Times.Once);
    }

    [Fact] public void HandlerFailurePropagatesInsteadOfRecursion()
    {
        var loop = new Mock<IGameLoop>();
        loop.Setup(x => x.CanProceed()).Throws<InvalidOperationException>();
        var error = Assert.Throws<AggregateException>(() => new GameLoopCommand(loop.Object).Execute());
        Assert.Collection(error.InnerExceptions, ex => Assert.IsType<InvalidOperationException>(ex),
            ex => Assert.IsType<ArgumentNullException>(ex));
    }

    [Fact] public void TickDifferenceDoesNotOverflow()
    {
        var container = new Mock<ICommandContainer>();
        container.SetupGet(x => x.Size).Returns(1);
        IoC.Resolve<ICommand>("IoC.Register", "Engine.Loop.Container", _ => container.Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Engine.Loop.FrameLimit", _ => 10).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Engine.Loop.StartTick.Get", _ => int.MinValue).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Engine.Loop.CurrentTick.Get", _ => int.MaxValue).Execute();
        new RegisterLoopCanProceedRuntimeCommand().Execute();
        Assert.False(IoC.Resolve<bool>("Engine.Loop.CanProceed.Runtime"));
    }
}