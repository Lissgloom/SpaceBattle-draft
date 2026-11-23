namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyMoveCommand : ICommand
{
    public void Execute() { IoC.Resolve<ICommand>("IoC.Register", "Commands.Move", (object[] args) => args.Length == 1 && args[0] is not null ? new MoveCommand(IoC.Resolve<IMoving>("Adapters.IMoving", args[0])) : throw new ArgumentException("Expected target.")).Execute(); }

}
