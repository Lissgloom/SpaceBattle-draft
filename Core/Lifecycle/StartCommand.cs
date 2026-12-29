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
        LifecycleGuard.RejectState(_startable.ActiveCommand is not null, "The operation is already active.");
        var repeatable = _startable.RepeatableCommand;
        var injectable = _startable.Injectable;
        var queued = _startable.QueuedCommand;
        var receiver = _startable.Receiver;

        ArgumentNullException.ThrowIfNull(repeatable);
        ArgumentNullException.ThrowIfNull(injectable);
        ArgumentNullException.ThrowIfNull(queued);
        ArgumentNullException.ThrowIfNull(receiver);
        LifecycleGuard.RequireSameProxy(injectable, queued, "The queued command must be the injectable wrapper.");

        void ClearCurrent()
        {
            if (ReferenceEquals(_startable.ActiveCommand, injectable)) _startable.ActiveCommand = null;
        }

        (repeatable as IQueuedLifecycle)?.Bind(queued, ClearCurrent);

        injectable.Inject(repeatable);
        try
        {
            receiver.Receive(queued);
            _startable.ActiveCommand = injectable;
        }
        catch (Exception original)
        {
            try
            {
                injectable.Deactivate();
                ClearCurrent();
            }
            catch (Exception cleanup) { throw new AggregateException(original, cleanup); }
            throw;
        }
    }
}
