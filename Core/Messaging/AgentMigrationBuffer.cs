namespace SpaceBattle.Lib;

public sealed class AgentMigrationBuffer : IDiagnosticAgentTurnCoordinator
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

    public bool Accept(AgentActionMessage message) => Handle(message) == MessageHandlingResult.Accepted;

    public MessageHandlingResult Handle(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lock (_gate)
        {
            if (_closed || (_clock is not null && !WindowIsOpen())) return MessageHandlingResult.RejectedQuarantineClosed;
            if (!_migrating) return _destination.Handle(message);
            if (_pending.Count == _capacity) return MessageHandlingResult.RejectedBufferFull;
            _pending.Enqueue(message.Snapshot());
            return MessageHandlingResult.Accepted;
        }
    }

    public int CompleteMigration(IAgentTurnCoordinator destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        lock (_gate)
        {
            if (!_migrating) throw new InvalidOperationException("No migration is in progress.");
            if (WindowIsOpen()) throw new InvalidOperationException("The quarantine window is still open.");
            _closed = true;
            int accepted = 0;
            while (_pending.TryPeek(out var message))
            {
                var result = destination.Handle(message);
                if (result == MessageHandlingResult.Accepted) accepted++;
                if (result is MessageHandlingResult.RejectedBufferFull or MessageHandlingResult.RejectedQuarantineClosed)
                    throw new InvalidOperationException($"Replay could not reach its destination: {result}.");
                _pending.Dequeue();
            }
            _destination = destination;
            _migrating = false;
            _closed = _clock is not null;
            return accepted;
        }
    }
}