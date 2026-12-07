namespace SpaceBattle.Lib;

public enum ForwardingResult { Accepted, Full, Closed }

public interface IForwardingRoute
{
    ForwardingResult TryForward(ICommand command, Action retryWhenReady);
}

public sealed class ForwardingGameProxy : ICommand, ICommandReceiver
{
    private readonly IForwardingRoute _destination;
    private readonly Queue<ICommand> _pending = new();
    private readonly int _capacity;
    private readonly object _gate = new();
    private readonly TaskCompletionSource<IReadOnlyList<ICommand>> _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _waiting;

    public ForwardingGameProxy(IForwardingRoute destination, int capacity)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _destination = destination;
        _capacity = capacity;
    }

    public Task<IReadOnlyList<ICommand>> Closed => _closed.Task;

    public void Receive(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        lock (_gate)
        {
            if (Closed.IsCompleted) throw new InvalidOperationException("The forwarding route is closed.");
            if (_pending.Count == _capacity) throw new InvalidOperationException("The forwarding queue is full.");
            _pending.Enqueue(command);
        }
    }

    public void Execute()
    {
        lock (_gate)
        {
            if (!_waiting) ForwardPending();
        }
    }

    private void Retry()
    {
        lock (_gate)
        {
            _waiting = false;
            ForwardPending();
        }
    }

    private void ForwardPending()
    {
        while (_pending.TryPeek(out var head))
        {
            var result = _destination.TryForward(head, Retry);
            if (result == ForwardingResult.Accepted)
            {
                _pending.Dequeue();
                continue;
            }
            if (result == ForwardingResult.Full)
            {
                _waiting = true;
                return;
            }
            _closed.SetResult(Array.AsReadOnly(_pending.ToArray()));
            _pending.Clear();
        }
    }
}