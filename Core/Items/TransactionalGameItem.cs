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
    private Frame? _current;
    private long _lastId;

    public TransactionalGameItem(IAtomicGameItem inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    public IGameItemTransaction BeginTransaction()
    {
        var next = checked(_lastId + 1);
        var frame = new Frame(this, next, _current);
        _lastId = next;
        return _current = frame;
    }

    public object GetProperty(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        for (var frame = _current; frame is not null; frame = frame.Parent)
            if (frame.Changes.TryGetValue(name, out var value)) return value;
        return _inner.GetProperty(name);
    }

    public void SetProperty(string name, object value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);
        if (_current is null) _inner.SetProperty(name, value);
        else _current.Changes[name] = value;
    }

    public void ExecuteInTransaction(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (_current is not null)
            throw new InvalidOperationException("A coordinated action must own the root property transaction.");
        var transaction = BeginTransaction();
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
            while (_current is { } frame) Discard(frame);
        }
    }

    private void Finish(Frame frame, bool commit)
    {
        if (!ReferenceEquals(_current, frame))
            throw new InvalidOperationException("Only the current transaction can be completed.");

        try
        {
            if (!commit) return;
            if (frame.Parent is { } parent)
                foreach (var (name, value) in frame.Changes) parent.Changes[name] = value;
            else
                _inner.Publish(new System.Collections.ObjectModel.ReadOnlyDictionary<string, object>(
                    new Dictionary<string, object>(frame.Changes, StringComparer.Ordinal)));
        }
        finally
        {
            Discard(frame);
        }
    }

    private void Discard(Frame frame)
    {
        _current = frame.Parent;
        frame.Changes.Clear();
        frame.Completed = true;
    }

    private sealed class Frame(TransactionalGameItem owner, long id, Frame? parent) : IGameItemTransaction
    {
        public long Id { get; } = id;
        public Frame? Parent { get; } = parent;
        public Dictionary<string, object> Changes { get; } = new(StringComparer.Ordinal);
        public bool Completed { get; set; }

        public void Commit() => owner.Finish(this, commit: true);
        public void Rollback() => owner.Finish(this, commit: false);
        public void Dispose()
        {
            if (!Completed) Rollback();
        }
    }
}