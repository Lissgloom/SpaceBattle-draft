namespace SpaceBattle.Lib;

// One instance per authenticated ingress route. Downstream Accept must not wait on this buffer.
public sealed class AgentMigrationBuffer : IAgentTurnCoordinator
{
    private readonly object _gate = new();
    private readonly Queue<AgentActionMessage> _pending = new();
    private readonly int _capacity;
    private IAgentTurnCoordinator _destination;
    private bool _migrating;
    private bool _closed;
    private TimeProvider? _clock;
    private long _started;
    private TimeSpan _window;

    public AgentMigrationBuffer(IAgentTurnCoordinator destination, int capacity)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _destination = destination;
        _capacity = capacity;
    }

    public void BeginMigration()
    {
        lock (_gate)
        {
            Begin();
        }
    }

    public void BeginMigration(TimeSpan ttl, TimeProvider clock)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(ttl, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(clock);
        var window = TimeSpan.FromTicks(checked(ttl.Ticks * 2));
        lock (_gate)
        {
            var started = clock.GetTimestamp();
            Begin();
            _clock = clock;
            _started = started;
            _window = window;
        }
    }

    private void Begin()
    {
        if (_migrating || _closed) throw new InvalidOperationException("The route is migrating or closed.");
        _migrating = true;
    }

    private bool WindowIsOpen() => _clock is not null && _clock.GetElapsedTime(_started) < _window;

    public bool Accept(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lock (_gate)
        {
            if (_closed || (_clock is not null && !WindowIsOpen())) return false;
            if (!_migrating) return _destination.Accept(message);
            if (_pending.Count == _capacity) return false;
            _pending.Enqueue(message.Snapshot());
            return true;
        }
    }

    public int CompleteMigration(IAgentTurnCoordinator destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        lock (_gate)
        {
            if (!_migrating) throw new InvalidOperationException("No migration is in progress.");
            if (WindowIsOpen()) throw new InvalidOperationException("The quarantine window is still open.");
            int accepted = 0;
            while (_pending.TryPeek(out var message))
            {
                if (destination.Accept(message)) accepted++;
                _pending.Dequeue();
            }
            _destination = destination;
            _migrating = false;
            _closed = _clock is not null;
            return accepted;
        }
    }
}