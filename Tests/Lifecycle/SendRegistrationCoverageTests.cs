using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class SendRegistrationCoverageTests : IocFixture
{
    [Fact]
    public void RegistrationRejectsNullContainerAndInvalidTargets()
    {
        Assert.Throws<ArgumentNullException>(() => new RegisterIoCDependencySendCommand(null!));
        new RegisterIoCDependencySendCommand(Ioc).Execute();
        Assert.Throws<ArgumentException>(() => Ioc.Resolve<ICommand>("Commands.Send"));
        Assert.Throws<ArgumentException>(() => Ioc.Resolve<ICommand>("Commands.Send", (object)null!));
        Assert.Throws<KeyNotFoundException>(() => Ioc.Resolve<ICommand>("Commands.Send", new GameItem()));
    }

    [Fact]
    public void ResolvedCommandSendsOriginalCommandToReceiver()
    {
        var target = new GameItem();
        var command = new EmptyCommand();
        var receiver = new Mock<ICommandReceiver>();
        var sendable = new Mock<ISendable>();
        sendable.SetupGet(x => x.Command).Returns(command);
        sendable.SetupGet(x => x.Receiver).Returns(receiver.Object);
        Ioc.Resolve<ICommand>("IoC.Register", "Adapters.ISendable", (object[] args) =>
        {
            Assert.Same(target, Assert.Single(args));
            return sendable.Object;
        }).Execute();
        new RegisterIoCDependencySendCommand(Ioc).Execute();
        var resolved = Ioc.Resolve<ICommand>("Commands.Send", target);
        Assert.IsType<SendCommand>(resolved);
        resolved.Execute();
        receiver.Verify(x => x.Receive(command), Times.Once);
    }
}