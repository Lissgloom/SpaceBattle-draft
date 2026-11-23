namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyActionsStopCommand : ICommand
{
    public void Execute() { IoC.Resolve<ICommand>("IoC.Register", "Actions.Stop", (object[] args) => args.Length == 1 && args[0] is not null ? new StopCommand(IoC.Resolve<IStoppable>("Adapters.IStoppable", args[0])) : throw new ArgumentException("Expected target.")).Execute(); }

}
