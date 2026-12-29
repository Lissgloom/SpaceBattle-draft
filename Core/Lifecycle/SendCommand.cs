namespace SpaceBattle.Lib;

public class SendCommand : ICommand
{
    private readonly ISendable _sendable;

    public SendCommand(ISendable sendable)
    {
        ArgumentNullException.ThrowIfNull(sendable);
        _sendable = sendable;
    }

    public void Execute()
    {
        var command = _sendable.Command;
        var receiver = _sendable.Receiver;

        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(receiver);

        receiver.Receive(command);
    }
}
