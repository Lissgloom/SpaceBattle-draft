namespace SpaceBattle.Lib;

public interface IGameItemTransaction : IDisposable
{
    long Id { get; }
    void Commit();
    void Rollback();
}

// The wrapper is owned by one synchronous game execution flow, like its scoped commands.
public sealed class TransactionalGameItem : IGameItem
{
    private readonly IGameItem _inner;
    private Frame? _current;
    private long _lastId;

    public TransactionalGameItem(IGameItem inner)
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
        using var transaction = BeginTransaction();
        command.Execute();
        transaction.Commit();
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
            else if (_inner is GameItem item)
                item.Publish(frame.Changes);
            else
                foreach (var (name, value) in frame.Changes) _inner.SetProperty(name, value);
        }
        finally
        {
            _current = frame.Parent;
            frame.Changes.Clear();
            frame.Completed = true;
        }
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