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
    private readonly IReadOnlyDictionary<ForwardingResult, Func<RetrySignal, bool>> _reactions;
    private RetrySignal? _retry;

    public ForwardingGameProxy(IForwardingRoute destination, int capacity)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _destination = destination;
        _capacity = capacity;
        _reactions = new Dictionary<ForwardingResult, Func<RetrySignal, bool>>
        {
            [ForwardingResult.Accepted] = Accept,
            [ForwardingResult.Full] = WaitForRetry,
            [ForwardingResult.Closed] = Close
        };
    }

    public Task<IReadOnlyList<ICommand>> Closed => _closed.Task;

    public void Receive(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        lock (_gate)
        {
            LoopGuard.RejectIf(Closed.IsCompleted, "The forwarding route is closed.");
            LoopGuard.RejectIf(_pending.Count == _capacity, "The forwarding queue is full.");
            _pending.Enqueue(command);
        }
    }

    public void Execute() => ForwardPending(null);

    private void Retry(RetrySignal signal) => ForwardPending(signal);

    private void ForwardPending(RetrySignal? ready)
    {
        var keepForwarding = true;
        while (keepForwarding)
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
                _retry = null;
                var react = _reactions.GetValueOrDefault(result)
                    ?? throw new InvalidOperationException("Unknown forwarding result.");
                keepForwarding = react(attempt);
            }
        }
    }

    private bool Accept(RetrySignal attempt)
    {
        _pending.Dequeue();
        return true;
    }

    private bool WaitForRetry(RetrySignal attempt)
    {
        if (attempt.Signaled) return true;
        attempt.Waiting = true;
        _retry = attempt;
        return false;
    }

    private bool Close(RetrySignal attempt)
    {
        _closed.SetResult(Array.AsReadOnly(_pending.ToArray()));
        _pending.Clear();
        return false;
    }

    private sealed class RetrySignal
    {
        public bool Signaled { get; set; }
        public bool Waiting { get; set; }
    }
}