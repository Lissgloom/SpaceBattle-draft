namespace SpaceBattle.Lib;

public sealed class GameScheduler
{
    private readonly object _gate = new();
    private readonly Queue<ScheduledGame> _ready = new();
    private readonly HashSet<Scope> _scopes = new();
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
            if (!_scopes.Add(scope)) throw new InvalidOperationException("The scope already belongs to a scheduled game.");
            return game;
        }
    }

    private readonly HashSet<ScheduledGame> _paused = new();

    public void SoftStop()
    {
        lock (_gate)
        {
            _stopping = true;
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
        if (_stopping) throw new InvalidOperationException("The scheduler is stopping.");
    }

    private void Offer(ScheduledGame game)
    {
        if (game.Paused || game.Scheduled || game.Mailbox.Size == 0) return;
        game.Scheduled = true;
        _ready.Enqueue(game);
        Monitor.Pulse(_gate);
    }

    private void Work()
    {
        while (true)
        {
            ScheduledGame game;
            lock (_gate)
            {
                while (_ready.Count == 0)
                {
                    if (_stopping && _running == 0) return;
                    Monitor.Wait(_gate);
                }
                game = _ready.Dequeue();
                _running++;
            }

            try { new InSeparateScopeCommand(new ActionCommand(() => RunSlice(game)), game.Scope).Execute(); }
            catch (Exception error)
            {
                _failures.Enqueue(error);
                // An infrastructure failure must not requeue the same broken slice indefinitely.
                lock (_gate) game.Mailbox.HardStop();
            }
            finally
            {
                lock (_gate)
                {
                    _running--;
                    game.Scheduled = false;
                    Offer(game);
                    if (_stopping) Monitor.PulseAll(_gate);
                }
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
            }
            try { command.Execute(); }
            catch (Exception error)
            {
                try { _onError(command, error).Execute(); }
                catch (Exception handlerError) { _failures.Enqueue(new AggregateException(error, handlerError)); }
            }
        }
    }

    private async Task CompleteAsync(Task[] workers)
    {
        await Task.WhenAll(workers).ConfigureAwait(false);
        if (!_failures.IsEmpty) throw new AggregateException(_failures);
    }

    public sealed class ScheduledGame : ICommandReceiver
    {
        private readonly GameScheduler _owner;
        internal BoundedCommandQueue Mailbox { get; }
        internal Scope Scope { get; }
        internal bool Scheduled { get; set; }
        internal bool Paused { get; set; }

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

        internal bool TryReceiveForwarded(ICommand command)
        {
            lock (_owner._gate)
            {
                if (_owner._stopping || !Mailbox.TryPushForwarded(command)) return false;
                _owner.Offer(this);
                return true;
            }
        }

        public void Pause()
        {
            lock (_owner._gate)
            {
                _owner.EnsureAccepting();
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