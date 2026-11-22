namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyMoveCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencyMoveCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute() { Ioc.Resolve<ICommand>("IoC.Register", "Commands.Move", (object[] args) => args.Length == 1 && args[0] is not null ? new MoveCommand(Ioc.Resolve<IMoving>("Adapters.IMoving", args[0])) : throw new ArgumentException("Expected target.")).Execute(); }

}
