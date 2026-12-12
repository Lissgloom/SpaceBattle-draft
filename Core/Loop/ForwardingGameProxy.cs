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

    public void Execute() => ForwardPending(null);

    private void Retry(RetrySignal signal) => ForwardPending(signal);

    private void ForwardPending(RetrySignal? ready)
    {
        while (true)
        {
            ICommand head;
            RetrySignal attempt;
            lock (_gate)
            {
                if (ready is not null)
                {
                    if (!ReferenceEquals(_retry, ready)) return;
                    ready.Signaled = true;
                    if (!ready.Waiting) return;
                    _retry = null;
                    ready = null;
                }
                if (_retry is not null || !_pending.TryPeek(out head!)) return;
                _retry = attempt = new RetrySignal();
            }

            ForwardingResult result;
            try { result = _destination.TryForward(head, () => Retry(attempt)); }
            catch
            {
                lock (_gate) _retry = null;
                throw;
            }

            lock (_gate)
            {
                if (result == ForwardingResult.Full && !attempt.Signaled)
                {
                    attempt.Waiting = true;
                    return;
                }
                _retry = null;
                switch (result)
                {
                    case ForwardingResult.Accepted:
                        _pending.Dequeue();
                        break;
                    case ForwardingResult.Full:
                        break;
                    case ForwardingResult.Closed:
                        _closed.SetResult(Array.AsReadOnly(_pending.ToArray()));
                        _pending.Clear();
                        return;
                    default:
                        throw new InvalidOperationException("Unknown forwarding result.");
                }
            }
        }
    }

    private sealed class RetrySignal
    {
        public bool Signaled { get; set; }
        public bool Waiting { get; set; }
    }
}