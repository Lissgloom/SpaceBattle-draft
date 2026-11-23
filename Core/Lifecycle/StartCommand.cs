namespace SpaceBattle.Lib;

public class StartCommand : ICommand
{
    private readonly IStartable _startable;

    public StartCommand(IStartable startable)
    {
        ArgumentNullException.ThrowIfNull(startable);
        _startable = startable;
    }

    public void Execute()
    {
        var repeatable = _startable.RepeatableCommand;
        var injectable = _startable.Injectable;
        var queued = _startable.QueuedCommand;
        var receiver = _startable.Receiver;

        ArgumentNullException.ThrowIfNull(repeatable);
        ArgumentNullException.ThrowIfNull(injectable);
        ArgumentNullException.ThrowIfNull(queued);
        ArgumentNullException.ThrowIfNull(receiver);

        injectable.Inject(repeatable);
        receiver.Receive(queued);
        _startable.ActiveCommand = injectable;
    }
}
