using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class LoopStrategiesRegistrationTests : IocFixture
{
    [Fact]
    public void StrategiesRejectArgumentsBeforeResolvingDependencies()
    {
        new RegisterLoopCanProceedInitializationCommand().Execute();
        new RegisterLoopCanProceedRuntimeCommand().Execute();
        new RegisterLoopCanProceedStandardCommand().Execute();
        foreach (var key in new[] { "Engine.Loop.CanProceed", "Engine.Loop.CanProceed.Init", "Engine.Loop.CanProceed.Runtime" })
            Assert.Equal("args", Assert.Throws<ArgumentException>(() => IoC.Resolve<bool>(key, 1)).ParamName);
    }
    [Theory]
    [InlineData(10, true)]
    [InlineData(0, false)]
    public void StandardStrategy_ChecksContainerSize(int size, bool expected)
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(size);
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();

        new RegisterLoopCanProceedStandardCommand().Execute();

        Assert.Equal(expected, IoC.Resolve<bool>("Engine.Loop.CanProceed"));
    }

    [Fact]
    public void InitStrategy_SetsStartTickAndLinksRuntime_WhenContainerNotEmpty()
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(1);

        int? recordedStartTick = null;
        var setStartTickMock = new Mock<SpaceBattle.Lib.ICommand>();

        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CurrentTick.Get", (object[] _) => (object)500).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.StartTick.Set", (object[] args) =>
        {
            recordedStartTick = (int)args[0];
            return setStartTickMock.Object;
        }).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CanProceed.Runtime", (object[] _) => (object)true).Execute();

        new RegisterLoopCanProceedInitializationCommand().Execute();

        Assert.True(IoC.Resolve<bool>("Engine.Loop.CanProceed.Init"));
        Assert.Equal(500, recordedStartTick);
        setStartTickMock.Verify(m => m.Execute(), Times.Once);
        Assert.True(IoC.Resolve<bool>("Engine.Loop.CanProceed"));
    }

    [Fact]
    public void InitStrategy_ReturnsFalseWithoutSwitching_WhenContainerEmpty()
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(0);

        var setStartTickMock = new Mock<SpaceBattle.Lib.ICommand>();

        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.StartTick.Set", (object[] _) => setStartTickMock.Object).Execute();

        new RegisterLoopCanProceedInitializationCommand().Execute();

        Assert.False(IoC.Resolve<bool>("Engine.Loop.CanProceed.Init"));
        setStartTickMock.Verify(m => m.Execute(), Times.Never);
    }

    [Fact]
    public void RuntimeStrategy_ReturnsTrue_WhenWithinLimitAndContainerNotEmpty()
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(3);

        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.FrameLimit", (object[] _) => (object)50).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.StartTick.Get", (object[] _) => (object)1000).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CurrentTick.Get", (object[] _) => (object)1020).Execute();

        new RegisterLoopCanProceedRuntimeCommand().Execute();

        Assert.True(IoC.Resolve<bool>("Engine.Loop.CanProceed.Runtime"));
    }

    [Theory]
    [InlineData(3, 10, 1000, 1015)]
    [InlineData(0, 50, 1000, 1005)]
    public void RuntimeStrategy_FallsBackToInit_WhenLimitExceededOrContainerEmpty(
        int size, int frameLimit, int startTick, int currentTick)
    {
        var containerMock = new Mock<ICommandContainer>();
        containerMock.SetupGet(c => c.Size).Returns(size);

        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.Container", (object[] _) => containerMock.Object).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.FrameLimit", (object[] _) => (object)frameLimit).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.StartTick.Get", (object[] _) => (object)startTick).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CurrentTick.Get", (object[] _) => (object)currentTick).Execute();
        IoC.Resolve<SpaceBattle.Lib.ICommand>("IoC.Register", "Engine.Loop.CanProceed.Init", (object[] _) => (object)true).Execute();

        new RegisterLoopCanProceedRuntimeCommand().Execute();

        Assert.False(IoC.Resolve<bool>("Engine.Loop.CanProceed.Runtime"));
        Assert.True(IoC.Resolve<bool>("Engine.Loop.CanProceed"));
    }
}
