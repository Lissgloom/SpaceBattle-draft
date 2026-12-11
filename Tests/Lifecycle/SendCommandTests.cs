using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class SendCommandTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenSendableIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new SendCommand(null!));
    }

    [Fact]
    public void Execute_PassesCommandToReceiver()
    {
        var commandToSend = new Mock<ICommand>();
        var receiverMock = new Mock<ICommandReceiver>();
        var sendable = new Mock<ISendable>();
        sendable.SetupGet(s => s.Command).Returns(commandToSend.Object);
        sendable.SetupGet(s => s.Receiver).Returns(receiverMock.Object);

        new SendCommand(sendable.Object).Execute();

        receiverMock.Verify(r => r.Receive(commandToSend.Object), Times.Once());
    }

    [Fact]
    public void Execute_ShouldThrow_WhenCommandOrReceiverIsNull()
    {
        var sendableNoCmd = new Mock<ISendable>();
        sendableNoCmd.SetupGet(s => s.Command).Returns((ICommand)null!);
        sendableNoCmd.SetupGet(s => s.Receiver).Returns(new Mock<ICommandReceiver>().Object);

        var sendableNoReceiver = new Mock<ISendable>();
        sendableNoReceiver.SetupGet(s => s.Command).Returns(new Mock<ICommand>().Object);
        sendableNoReceiver.SetupGet(s => s.Receiver).Returns((ICommandReceiver)null!);

        Assert.Throws<ArgumentNullException>(() => new SendCommand(sendableNoCmd.Object).Execute());
        Assert.Throws<ArgumentNullException>(() => new SendCommand(sendableNoReceiver.Object).Execute());
    }

    [Fact]
    public void Execute_PropagatesException_WhenReceiverFails()
    {
        var commandToSend = new Mock<ICommand>();
        var receiverMock = new Mock<ICommandReceiver>();
        var error = new InvalidOperationException("Receiver rejected command");
        receiverMock.Setup(r => r.Receive(commandToSend.Object)).Throws(error);

        var sendable = new Mock<ISendable>();
        sendable.SetupGet(s => s.Command).Returns(commandToSend.Object);
        sendable.SetupGet(s => s.Receiver).Returns(receiverMock.Object);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => new SendCommand(sendable.Object).Execute()));
        receiverMock.Verify(r => r.Receive(commandToSend.Object), Times.Once);
    }
}
