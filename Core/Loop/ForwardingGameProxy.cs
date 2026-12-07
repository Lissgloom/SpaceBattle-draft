namespace SpaceBattle.Lib;

public sealed class ForwardingGameProxy : ICommand, ICommandReceiver
{
    private readonly GameScheduler.ScheduledGame _destination;
    private readonly BoundedCommandQueue _pending;
    private readonly object _drain = new();

    public ForwardingGameProxy(GameScheduler.ScheduledGame destination, int capacity)
    {
        ArgumentNullException.ThrowIfNull(destination);
        _destination = destination;
        _pending = new BoundedCommandQueue(capacity);
    }

    public void Receive(ICommand command) => _pending.Receive(command);

    // Keep the head across quanta until the destination explicitly accepts it.
    private ICommand? _head;

    public void Execute()
    {
        lock (_drain)
        {
            if (_head is null && _pending.Size != 0) _head = _pending.Pull();
            if (_head is not null && _destination.TryReceiveForwarded(_head)) _head = null;
        }
    }
}