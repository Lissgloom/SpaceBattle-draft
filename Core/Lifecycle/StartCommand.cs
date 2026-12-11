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
        if (_startable.ActiveCommand is not null)
            throw new InvalidOperationException("The operation is already active.");
        var repeatable = _startable.RepeatableCommand;
        var injectable = _startable.Injectable;
        var queued = _startable.QueuedCommand;
        var receiver = _startable.Receiver;

        ArgumentNullException.ThrowIfNull(repeatable);
        ArgumentNullException.ThrowIfNull(injectable);
        ArgumentNullException.ThrowIfNull(queued);
        ArgumentNullException.ThrowIfNull(receiver);
        if (!ReferenceEquals(injectable, queued))
            throw new ArgumentException("The queued command must be the injectable wrapper.");
        if (repeatable is RepeaterCommand repeater && !repeater.UsesEntry(queued))
            throw new ArgumentException("The repeater must schedule the same proxy.");

        injectable.Inject(repeatable);
        try
        {
            receiver.Receive(queued);
            _startable.ActiveCommand = injectable;
        }
        catch
        {
            injectable.Inject(new EmptyCommand());
            if (_startable.ActiveCommand is not null) _startable.ActiveCommand = null;
            throw;
        }
    }
}
