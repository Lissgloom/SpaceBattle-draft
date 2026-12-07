namespace SpaceBattle.Lib;

// One instance per authenticated ingress route. Downstream Accept must not wait on this buffer.
public sealed class AgentMigrationBuffer : IAgentTurnCoordinator
{
    private readonly object _gate = new();
    private readonly Queue<AgentActionMessage> _pending = new();
    private readonly int _capacity;
    private IAgentTurnCoordinator _destination;
    private bool _migrating;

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
            if (_migrating) throw new InvalidOperationException("Migration is already in progress.");
            _migrating = true;
        }
    }

    public bool Accept(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lock (_gate)
        {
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
            int accepted = 0;
            while (_pending.TryPeek(out var message))
            {
                if (destination.Accept(message)) accepted++;
                _pending.Dequeue();
            }
            _destination = destination;
            _migrating = false;
            return accepted;
        }
    }
}