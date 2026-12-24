namespace SpaceBattle.Lib;

public sealed class GameScheduler
{
    private readonly object _gate = new();
    private readonly LinkedList<Action> _ready = new();
    private readonly Dictionary<ScheduledGame, List<Action>> _forwardingWaiters = new();
    private readonly HashSet<Scope> _scopes = new();
    private readonly IReadOnlyDictionary<ForwardingResult, Action<ScheduledGame, Action>> _forwardingActions;
    private readonly TimeProvider _clock;
    private readonly TimeSpan _quantum;
    private readonly int _commandLimit;
    private readonly Func<ICommand, Exception, ICommand> _onError;
    private readonly System.Collections.Concurrent.ConcurrentQueue<Exception> _failures = new();
    private bool _stopping;
    private int _running;

    public GameScheduler(int workerCount, int commandLimit, TimeSpan quantum, TimeProvider clock,
        Func<ICommand, Exception, ICommand> onError)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workerCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(commandLimit);
        ArgumentOutOfRangeException.ThrowIfLessThan(quantum, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(onError);
        _clock = clock;
        _quantum = quantum;
        _commandLimit = commandLimit;
        _onError = onError;
        _forwardingActions = new Dictionary<ForwardingResult, Action<ScheduledGame, Action>>
        {
            [ForwardingResult.Accepted] = (game, _) => Offer(game),
            [ForwardingResult.Full] = WaitForSpace,
            [ForwardingResult.Closed] = (_, _) => { }
        };

        var workers = new Task[workerCount];
        for (int i = 0; i < workers.Length; i++)
            workers[i] = Task.Factory.StartNew(Work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Completion = CompleteAsync(workers);
    }

    public Task Completion { get; }

    public ScheduledGame AddGame(Scope scope, int capacity)
    {
        ArgumentNullException.ThrowIfNull(scope);
        var game = new ScheduledGame(this, scope, capacity);
        lock (_gate)
        {
            EnsureAccepting();
            LoopGuard.RejectIf(!_scopes.Add(scope), "The scope already belongs to a scheduled game.");
            return game;
        }
    }

    private readonly HashSet<ScheduledGame> _paused = new();

    public int RegisteredGameCount { get { lock (_gate) return _scopes.Count; } }

    private bool TryUnregister(ScheduledGame game)
    {
        lock (_gate)
        {
            if (game.Removed) return false;
            game.Removed = true;
            game.Mailbox.HardStop();
            _paused.Remove(game);
            NotifyForwarders(game);
            if (game.ReadyEntry is { List: not null } entry)
            {
                _ready.Remove(entry);
                game.ReadyEntry = null;
                game.Scheduled = false;
            }
            if (!game.Scheduled) _scopes.Remove(game.Scope);
            return true;
        }
    }

    public void SoftStop()
    {
        lock (_gate)
        {
            _stopping = true;
            foreach (var retries in _forwardingWaiters.Values) ScheduleRetries(retries);
            _forwardingWaiters.Clear();
            foreach (var game in _paused)
            {
                game.Paused = false;
                Offer(game);
            }
            _paused.Clear();
            Monitor.PulseAll(_gate);
        }
    }

    private void EnsureAccepting()
    {
        LoopGuard.RejectIf(_stopping, "The scheduler is stopping.");
    }

    private void Offer(ScheduledGame game)
    {
        if (game.Removed || game.Paused || game.Scheduled || game.Mailbox.Size == 0) return;
        game.Scheduled = true;
        game.ReadyEntry = _ready.AddLast(() => RunGame(game));
        Monitor.Pulse(_gate);
    }

    private void ScheduleRetries(List<Action> retries)
    {
        foreach (var retry in retries) _ready.AddLast(retry);
        Monitor.PulseAll(_gate);
    }

    private void WaitForSpace(ScheduledGame game, Action retry)
    {
        if (!_forwardingWaiters.TryGetValue(game, out var retries))
            _forwardingWaiters.Add(game, retries = new List<Action>());
        retries.Add(retry);
    }

    private void NotifyForwarders(ScheduledGame game)
    {
        if (_forwardingWaiters.Remove(game, out var retries)) ScheduleRetries(retries);
    }

    private void Work()
    {
        while (true)
        {
            Action slice;
            lock (_gate)
            {
                while (_ready.Count == 0)
                {
                    if (_stopping && _running == 0) return;
                    Monitor.Wait(_gate);
                }
                slice = _ready.First!.Value;
                _ready.RemoveFirst();
                _running++;
            }

            try { slice(); }
            catch (Exception error) { _failures.Enqueue(error); }
            finally
            {
                lock (_gate)
                {
                    _running--;
                    if (_stopping) Monitor.PulseAll(_gate);
                }
            }
        }
    }

    private void RunGame(ScheduledGame game)
    {
        lock (_gate) game.ReadyEntry = null;
        try { new InSeparateScopeCommand(new ActionCommand(() => RunSlice(game)), game.Scope).Execute(); }
        catch
        {
            lock (_gate)
            {
                game.Mailbox.HardStop();
                NotifyForwarders(game);
            }
            throw;
        }
        finally
        {
            lock (_gate)
            {
                game.Scheduled = false;
                if (game.Removed) _scopes.Remove(game.Scope);
                else Offer(game);
            }
        }
    }

    private void RunSlice(ScheduledGame game)
    {
        long start = _clock.GetTimestamp();
        for (int i = 0; i < _commandLimit; i++)
        {
            if (i != 0 && _clock.GetElapsedTime(start) >= _quantum) return;
            ICommand command;
            lock (_gate)
            {
                if (game.Paused || game.Mailbox.Size == 0) return;
                command = game.Mailbox.Pull();
                NotifyForwarders(game);
            }
            try { new InSeparateScopeCommand(command, game.Scope).Execute(); }
            catch (Exception error)
            {
                try
                {
                    ICommand handler = null!;
                    var create = new ActionCommand(() => handler = _onError(command, error));
                    new InSeparateScopeCommand(create, game.Scope).Execute();
                    new InSeparateScopeCommand(handler, game.Scope).Execute();
                }
                catch (Exception handlerError) { _failures.Enqueue(new AggregateException(error, handlerError)); }
            }
        }
    }

    private async Task CompleteAsync(Task[] workers)
    {
        await Task.WhenAll(workers).ConfigureAwait(false);
        if (!_failures.IsEmpty) throw new AggregateException(_failures);
    }

    public sealed class ScheduledGame : ICommandReceiver, IForwardingRoute
    {
        private readonly GameScheduler _owner;
        internal BoundedCommandQueue Mailbox { get; }
        internal Scope Scope { get; }
        internal bool Scheduled { get; set; }
        internal bool Paused { get; set; }
        internal bool Removed { get; set; }
        internal LinkedListNode<Action>? ReadyEntry { get; set; }

        public bool TryUnregister() => _owner.TryUnregister(this);

        internal ScheduledGame(GameScheduler owner, Scope scope, int capacity)
        {
            _owner = owner;
            Scope = scope;
            Mailbox = new BoundedCommandQueue(capacity);
        }

        public void Receive(ICommand command)
        {
            lock (_owner._gate)
            {
                _owner.EnsureAccepting();
                Mailbox.Receive(command);
                _owner.Offer(this);
            }
        }

        public ForwardingResult TryForward(ICommand command, Action retryWhenReady)
        {
            ArgumentNullException.ThrowIfNull(command);
            ArgumentNullException.ThrowIfNull(retryWhenReady);
            lock (_owner._gate)
            {
                if (_owner._stopping) return ForwardingResult.Closed;
                var result = Mailbox.TryPushForwarded(command);
                _owner._forwardingActions[result](this, retryWhenReady);
                return result;
            }
        }

        public void SoftStop()
        {
            lock (_owner._gate)
            {
                Mailbox.SoftStop();
                Paused = false;
                _owner._paused.Remove(this);
                _owner.NotifyForwarders(this);
                _owner.Offer(this);
            }
        }

        public void Pause()
        {
            lock (_owner._gate)
            {
                _owner.EnsureAccepting();
                if (Removed) return;
                Paused = true;
                _owner._paused.Add(this);
            }
        }

        public void Wake()
        {
            lock (_owner._gate)
            {
                _owner.EnsureAccepting();
                Paused = false;
                _owner._paused.Remove(this);
                _owner.Offer(this);
            }
        }
    }
}