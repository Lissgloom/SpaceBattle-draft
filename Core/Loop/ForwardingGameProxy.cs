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
    private RetrySignal? _retry;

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
            if (_retry is null) ForwardPending();
        }
    }

    private void Retry(RetrySignal signal)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_retry, signal)) return;
            signal.Signaled = true;
            if (!signal.Waiting) return;
            _retry = null;
            ForwardPending();
        }
    }

    private void ForwardPending()
    {
        while (_pending.TryPeek(out var head))
        {
            var signal = new RetrySignal();
            _retry = signal;
            ForwardingResult result;
            try { result = _destination.TryForward(head, () => Retry(signal)); }
            catch { _retry = null; throw; }
            if (result == ForwardingResult.Accepted)
            {
                _retry = null;
                _pending.Dequeue();
                continue;
            }
            if (result == ForwardingResult.Full)
            {
                if (signal.Signaled)
                {
                    _retry = null;
                    continue;
                }
                signal.Waiting = true;
                return;
            }
            _retry = null;
            if (result != ForwardingResult.Closed) throw new InvalidOperationException("Unknown forwarding result.");
            _closed.SetResult(Array.AsReadOnly(_pending.ToArray()));
            _pending.Clear();
        }
    }

    private sealed class RetrySignal
    {
        public bool Signaled { get; set; }
        public bool Waiting { get; set; }
    }
}