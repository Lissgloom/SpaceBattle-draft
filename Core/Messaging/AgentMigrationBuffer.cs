namespace SpaceBattle.Lib;

public sealed class AgentMigrationBuffer : IDiagnosticAgentTurnCoordinator
{
    private readonly object _gate = new();
    private readonly int _capacity;
    private IState _state;
    private Buffering? _migration;
    private bool _isCompleting;

    public AgentMigrationBuffer(IAgentTurnCoordinator destination, int capacity)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _state = new Forwarding(destination);
        _capacity = capacity;
    }

    public void BeginMigration()
    {
        lock (_gate) Begin(new Buffering(_capacity, destination => new Forwarding(destination)));
    }

    public void BeginMigration(TimeSpan ttl, TimeProvider clock)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(ttl, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(clock);
        var window = TimeSpan.FromTicks(checked(ttl.Ticks * 2));
        lock (_gate)
        {
            var started = clock.GetTimestamp();
            Begin(new Buffering(_capacity, _ => new Closed(), () => clock.GetElapsedTime(started) < window));
        }
    }

    private void Begin(Buffering migration)
    {
        MessagingGuard.EnsureState(_state is Forwarding, "The route is migrating or closed.");
        _state = _migration = migration;
    }

    public bool Accept(AgentActionMessage message) => Handle(message) == MessageHandlingResult.Accepted;

    public MessageHandlingResult Handle(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lock (_gate) return _state.Handle(message);
    }

    public int CompleteMigration(IAgentTurnCoordinator destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        lock (_gate)
        {
            MessagingGuard.EnsureState(!_isCompleting, "Migration replay is already in progress.");
            var migration = _migration ?? throw new InvalidOperationException("No migration is in progress.");
            _isCompleting = true;
            try
            {
                migration.RequireReady();
                _state = new Closed();
                var accepted = migration.Replay(destination);
                _state = migration.Finish(destination);
                _migration = null;
                return accepted;
            }
            finally { _isCompleting = false; }
        }
    }

    private interface IState
    {
        MessageHandlingResult Handle(AgentActionMessage message);
    }

    private sealed class Forwarding(IAgentTurnCoordinator destination) : IState
    {
        public MessageHandlingResult Handle(AgentActionMessage message) => destination.Handle(message);
    }

    private sealed class Closed : IState
    {
        public MessageHandlingResult Handle(AgentActionMessage message) => MessageHandlingResult.RejectedQuarantineClosed;
    }

    private sealed class Buffering(int capacity, Func<IAgentTurnCoordinator, IState> finish,
        Func<bool>? windowIsOpen = null) : IState
    {
        private readonly Queue<AgentActionMessage> _pending = new();

        public MessageHandlingResult Handle(AgentActionMessage message)
        {
            if (windowIsOpen?.Invoke() == false) return MessageHandlingResult.RejectedQuarantineClosed;
            if (_pending.Count == capacity) return MessageHandlingResult.RejectedBufferFull;
            _pending.Enqueue(message.Snapshot());
            return MessageHandlingResult.Accepted;
        }

        public void RequireReady() =>
            MessagingGuard.EnsureState(windowIsOpen?.Invoke() != true, "The quarantine window is still open.");

        public IState Finish(IAgentTurnCoordinator destination) => finish(destination);

        public int Replay(IAgentTurnCoordinator destination)
        {
            int accepted = 0;
            while (_pending.TryPeek(out var message))
            {
                var result = destination.Handle(message);
                if (result == MessageHandlingResult.Accepted) accepted++;
                if (result is MessageHandlingResult.RejectedBufferFull or MessageHandlingResult.RejectedQuarantineClosed ||
                    result == MessageHandlingResult.RejectedByCoordinator && destination is not IDiagnosticAgentTurnCoordinator)
                    throw new InvalidOperationException($"Replay could not reach its destination: {result}.");
                _pending.Dequeue();
            }
            return accepted;
        }
    }
}
