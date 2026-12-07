namespace SpaceBattle.Lib;

public sealed class BoundedCommandQueue : ICommandContainer, ICommandReceiver, IWorkerMailbox
{
    private readonly object _gate = new();
    private readonly Queue<ICommand> _queue = new();
    private readonly int _capacity;
    private bool _closed;

    public BoundedCommandQueue(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
    }

    public int Size { get { lock (_gate) return _queue.Count; } }
    public void Receive(ICommand command) => Push(command);

    public void Push(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        lock (_gate)
        {
            if (_closed) throw new InvalidOperationException("The command queue is closed.");
            if (_queue.Count == _capacity) throw new InvalidOperationException("The command queue is full.");
            _queue.Enqueue(command);
            Monitor.Pulse(_gate);
        }
    }

    public ICommand Pull()
    {
        lock (_gate) return _queue.Dequeue();
    }

    internal ForwardingResult TryPushForwarded(ICommand command)
    {
        lock (_gate)
        {
            if (_closed) return ForwardingResult.Closed;
            if (_queue.Count == _capacity) return ForwardingResult.Full;
            _queue.Enqueue(command);
            Monitor.Pulse(_gate);
            return ForwardingResult.Accepted;
        }
    }

    public ICommand? TakeUntilClosed()
    {
        lock (_gate)
        {
            while (_queue.Count == 0 && !_closed) Monitor.Wait(_gate);
            return _queue.TryDequeue(out var command) ? command : null;
        }
    }

    public void SoftStop()
    {
        lock (_gate)
        {
            _closed = true;
            Monitor.PulseAll(_gate);
        }
    }

    public void HardStop()
    {
        lock (_gate)
        {
            _closed = true;
            _queue.Clear();
            Monitor.PulseAll(_gate);
        }
    }
}