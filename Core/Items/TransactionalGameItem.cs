namespace SpaceBattle.Lib;

public interface IGameItemTransaction : IDisposable
{
    long Id { get; }
    void Commit();
    void Rollback();
}

public sealed class TransactionalGameItem : IGameItem
{
    private readonly IAtomicGameItem _inner;
    private readonly object _gate = new();
    private Frame? _current;
    private long _lastId;
    private int _owner;
    private bool _coordinating;
    private bool _isPublishing;

    public TransactionalGameItem(IAtomicGameItem inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    public IGameItemTransaction BeginTransaction() => Begin(coordinated: false);

    internal void RequireWritableTransaction()
    {
        lock (_gate)
        {
            EnsureOwnerOrIdle();
            if (_current is null) throw new InvalidOperationException("An active property transaction is required.");
        }
    }

    private Frame Begin(bool coordinated)
    {
        lock (_gate)
        {
            EnsureOwnerOrIdle();
            if (coordinated && _owner != 0)
                throw new InvalidOperationException("A coordinated action must own the root property transaction.");
            var next = checked(_lastId + 1);
            var frame = new Frame(this, next, _current);
            _lastId = next;
            _owner = Environment.CurrentManagedThreadId;
            if (coordinated) _coordinating = true;
            return _current = frame;
        }
    }

    public object GetProperty(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (_gate)
        {
            if (_owner == Environment.CurrentManagedThreadId)
                for (var frame = _current; frame is not null; frame = frame.Parent)
                    if (frame.Changes.TryGetValue(name, out var value)) return value;
        }
        return _inner.GetProperty(name);
    }

    public void SetProperty(string name, object value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);
        lock (_gate)
        {
            EnsureOwnerOrIdle();
            if (_current is null) _inner.SetProperty(name, value);
            else _current.Changes[name] = value;
        }
    }

    private void EnsureOwnerOrIdle()
    {
        if (_owner != 0 && _owner != Environment.CurrentManagedThreadId)
            throw new InvalidOperationException("The property transaction belongs to another thread.");
        if (_isPublishing)
            throw new InvalidOperationException("The property transaction is publishing.");
    }

    public void ExecuteInTransaction(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var transaction = Begin(coordinated: true);
        try
        {
            TransactionCoordinator.Execute(context => TransactionCoordinator.Apply(command, context), () =>
            {
                if (!ReferenceEquals(_current, transaction))
                    throw new InvalidOperationException("The coordinated action left a nested transaction open.");
                transaction.Commit();
            });
        }
        finally
        {
            lock (_gate)
            {
                while (_current is { } frame) Discard(frame);
                _coordinating = false;
                _owner = 0;
            }
        }
    }

    private void Finish(Frame frame, bool commit, bool disposing = false)
    {
        IReadOnlyDictionary<string, object> snapshot;
        lock (_gate)
        {
            if (disposing && frame.Completed) return;
            EnsureOwnerOrIdle();
            if (!ReferenceEquals(_current, frame))
                throw new InvalidOperationException("Only the current transaction can be completed.");
            if (!commit || frame.Parent is not null)
            {
                if (commit)
                    foreach (var (name, value) in frame.Changes) frame.Parent!.Changes[name] = value;
                Discard(frame);
                return;
            }
            snapshot = new System.Collections.ObjectModel.ReadOnlyDictionary<string, object>(
                new Dictionary<string, object>(frame.Changes, StringComparer.Ordinal));
            _isPublishing = true;
        }
        try
        {
            _inner.Publish(snapshot);
        }
        finally
        {
            lock (_gate)
            {
                _isPublishing = false;
                Discard(frame);
            }
        }
    }

    private void Discard(Frame frame)
    {
        _current = frame.Parent;
        frame.Changes.Clear();
        frame.Completed = true;
        if (_current is null && !_coordinating) _owner = 0;
    }

    private sealed class Frame(TransactionalGameItem owner, long id, Frame? parent) : IGameItemTransaction
    {
        public long Id { get; } = id;
        public Frame? Parent { get; } = parent;
        public Dictionary<string, object> Changes { get; } = new(StringComparer.Ordinal);
        public bool Completed { get; set; }

        public void Commit() => owner.Finish(this, commit: true);
        public void Rollback() => owner.Finish(this, commit: false);
        public void Dispose() => owner.Finish(this, commit: false, disposing: true);
    }
}