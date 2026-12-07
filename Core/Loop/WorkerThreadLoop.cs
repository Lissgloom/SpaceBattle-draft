namespace SpaceBattle.Lib;

// One loop instance has exactly one consumer. CanProceed claims the next command.
public sealed class WorkerThreadLoop : IGameLoop
{
    private readonly IWorkerMailbox _mailbox;
    private readonly Func<ICommand?, Exception, ICommand> _errorHandler;
    private ICommand? _claimed;

    public WorkerThreadLoop(IWorkerMailbox mailbox, Func<ICommand?, Exception, ICommand> errorHandler)
    {
        ArgumentNullException.ThrowIfNull(mailbox);
        ArgumentNullException.ThrowIfNull(errorHandler);
        _mailbox = mailbox;
        _errorHandler = errorHandler;
    }

    public bool CanProceed() => (_claimed ??= _mailbox.TakeUntilClosed()) is not null;

    public ICommand FetchNext()
    {
        var command = _claimed ?? throw new InvalidOperationException("No command was claimed.");
        _claimed = null;
        return command;
    }

    public ICommand HandleError(ICommand? failedCommand, Exception exception) => _errorHandler(failedCommand, exception);
}