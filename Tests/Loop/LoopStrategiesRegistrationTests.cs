using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class LoopStrategiesRegistrationTests : IocFixture
{
    [Theory]
    [InlineData(10, true)]
    [InlineData(0, false)]
    public void StandardStrategy_ChecksContainerSize(int size, bool expected)
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(size);
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();

        new RegisterLoopCanProceedStandardCommand(Ioc).Execute();

        Assert.Equal(expected, Ioc.Resolve<bool>("Engine.Loop.CanProceed"));
    }

    [Fact]
    public void InitStrategy_SetsStartTickAndLinksRuntime_WhenContainerNotEmpty()
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(1);

        int? recordedStartTick = null;
        var setStartTickMock = new Mock<SpaceBattle.Lib.ICommand>();

        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CurrentTick.Get", (object[] _) => (object)500).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.StartTick.Set", (object[] args) =>
        {
            recordedStartTick = (int)args[0];
            return setStartTickMock.Object;
        }).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CanProceed.Runtime", (object[] _) => (object)true).Execute();

        new RegisterLoopCanProceedInitializationCommand(Ioc).Execute();

        Assert.True(Ioc.Resolve<bool>("Engine.Loop.CanProceed.Init"));
        Assert.Equal(500, recordedStartTick);
        setStartTickMock.Verify(m => m.Execute(), Times.Once);
        Assert.True(Ioc.Resolve<bool>("Engine.Loop.CanProceed"));
    }

    [Fact]
    public void InitStrategy_ReturnsFalseWithoutSwitching_WhenContainerEmpty()
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(0);

        var setStartTickMock = new Mock<SpaceBattle.Lib.ICommand>();

        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.StartTick.Set", (object[] _) => setStartTickMock.Object).Execute();

        new RegisterLoopCanProceedInitializationCommand(Ioc).Execute();

        Assert.False(Ioc.Resolve<bool>("Engine.Loop.CanProceed.Init"));
        setStartTickMock.Verify(m => m.Execute(), Times.Never);
    }

    [Fact]
    public void RuntimeStrategy_ReturnsTrue_WhenWithinLimitAndContainerNotEmpty()
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(3);

        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.FrameLimit", (object[] _) => (object)50).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.StartTick.Get", (object[] _) => (object)1000).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CurrentTick.Get", (object[] _) => (object)1020).Execute();

        new RegisterLoopCanProceedRuntimeCommand(Ioc).Execute();

        Assert.True(Ioc.Resolve<bool>("Engine.Loop.CanProceed.Runtime"));
    }

    [Theory]
    [InlineData(3, 10, 1000, 1015)]
    [InlineData(0, 50, 1000, 1005)]
    public void RuntimeStrategy_FallsBackToInit_WhenLimitExceededOrContainerEmpty(
        int size, int frameLimit, int startTick, int currentTick)
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(size);

        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.FrameLimit", (object[] _) => (object)frameLimit).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.StartTick.Get", (object[] _) => (object)startTick).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CurrentTick.Get", (object[] _) => (object)currentTick).Execute();
        Ioc.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CanProceed.Init", (object[] _) => (object)true).Execute();

        new RegisterLoopCanProceedRuntimeCommand(Ioc).Execute();

        Assert.False(Ioc.Resolve<bool>("Engine.Loop.CanProceed.Runtime"));
        Assert.True(Ioc.Resolve<bool>("Engine.Loop.CanProceed"));
    }
}
