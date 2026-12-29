namespace SpaceBattle.Lib;

public class CommandInjectableCommand : ICommand, ICommandInjectable
{
    private readonly object _gate = new();
    private readonly State _stopped = new Stopped();
    private State _state = new Unbound();

    internal bool Targets(ICommand command) => Volatile.Read(ref _state).Targets(command);

    public void Inject(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        for (var next = command as CommandInjectableCommand; next is not null; next = Volatile.Read(ref next._state).Next)
            if (ReferenceEquals(next, this)) throw new ArgumentException("A proxy cannot target itself.", nameof(command));
        lock (_gate) Volatile.Write(ref _state, _state.Inject(command));
    }

    public void Deactivate()
    {
        lock (_gate) Volatile.Write(ref _state, _stopped);
    }

    public void Execute() => Volatile.Read(ref _state).Execute();

    private abstract class State
    {
        public virtual State Inject(ICommand command) => new Active(command);
        public virtual CommandInjectableCommand? Next => null;
        public virtual bool Targets(ICommand command) => false;
        public abstract void Execute();
    }

    private sealed class Unbound : State
    {
        public override void Execute() => throw new InvalidOperationException("Command was not injected.");
    }

    private sealed class Active(ICommand target) : State
    {
        public override CommandInjectableCommand? Next => target as CommandInjectableCommand;
        public override bool Targets(ICommand command) => ReferenceEquals(target, command);
        public override void Execute() => target.Execute();
    }

    private sealed class Stopped : State
    {
        public override State Inject(ICommand command) =>
            throw new InvalidOperationException("The proxy is stopped. A new start requires a fresh proxy.");

        public override void Execute() { }
    }
}
