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
        return HandleSnapshot(message.Snapshot());
    }

    internal MessageHandlingResult HandleSnapshot(AgentActionMessage snapshot)
    {
        Func<bool>? windowIsOpen;
        lock (_gate)
        {
            windowIsOpen = (_state as Buffering)?.WindowIsOpen;
            if (windowIsOpen is null) return _state.Handle(snapshot);
        }

        if (!windowIsOpen()) return MessageHandlingResult.RejectedQuarantineClosed;
        lock (_gate) return _state.Handle(snapshot);
    }

    public int CompleteMigration(IAgentTurnCoordinator destination)
    {
        MessagingGuard.EnsureState(CompleteMigration(destination, out var accepted), "Replay destination unavailable.");
        return accepted;
    }

    public bool CompleteMigration(IAgentTurnCoordinator destination, out int accepted)
    {
        ArgumentNullException.ThrowIfNull(destination);
        for (var next = destination as AgentMigrationBuffer; next is not null; next = Volatile.Read(ref next._state).Next)
            if (ReferenceEquals(next, this)) throw new ArgumentException("Cyclic migration route.", nameof(destination));
        lock (_gate)
        {
            MessagingGuard.EnsureState(!_isCompleting, "Migration replay is already in progress.");
            var migration = _migration ?? throw new InvalidOperationException("No migration is in progress.");
            _isCompleting = true;
            try
            {
                migration.RequireReady();
                _state = new Closed();
                if (!migration.Replay(destination, out accepted)) return false;
                _state = migration.Finish(destination);
                _migration = null;
                return true;
            }
            finally { _isCompleting = false; }
        }
    }

    private interface IState
    {
        AgentMigrationBuffer? Next => null;
        MessageHandlingResult Handle(AgentActionMessage message);
    }

    private sealed class Forwarding(IAgentTurnCoordinator destination) : IState
    {
        public AgentMigrationBuffer? Next => destination as AgentMigrationBuffer;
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
        public Func<bool>? WindowIsOpen { get; } = windowIsOpen;

        public MessageHandlingResult Handle(AgentActionMessage message)
        {
            if (_pending.Count >= capacity) return MessageHandlingResult.RejectedBufferFull;
            _pending.Enqueue(message);
            return MessageHandlingResult.Accepted;
        }

        public void RequireReady() =>
            MessagingGuard.EnsureState(WindowIsOpen?.Invoke() != true, "The quarantine window is still open.");

        public IState Finish(IAgentTurnCoordinator destination) => finish(destination);

        public bool Replay(IAgentTurnCoordinator destination, out int accepted)
        {
            accepted = 0;
            while (_pending.TryPeek(out var message))
            {
                var result = Deliver(destination, message);
                if (result is MessageHandlingResult.RejectedBufferFull or MessageHandlingResult.RejectedQuarantineClosed
                    or MessageHandlingResult.RejectedTemporarily) return false;
                if (result == MessageHandlingResult.Accepted) accepted++;
                _pending.Dequeue();
            }
            return true;
        }

        private static MessageHandlingResult Deliver(IAgentTurnCoordinator destination, AgentActionMessage message)
        {
            try { return destination.Handle(message); }
            catch (UnauthorizedAccessException) { return MessageHandlingResult.RejectedUnauthorized; }
            catch (ArgumentException) { return MessageHandlingResult.RejectedInvalidPayload; }
            catch (Exception error) when (error is IOException or TimeoutException or System.Net.Http.HttpRequestException
                or System.Net.Sockets.SocketException or System.Net.WebSockets.WebSocketException or InvalidOperationException)
            {
                return MessageHandlingResult.RejectedTemporarily;
            }
        }
    }
}
