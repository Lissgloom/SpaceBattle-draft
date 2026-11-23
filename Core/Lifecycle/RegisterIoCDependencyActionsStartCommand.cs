namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyActionsStartCommand : ICommand
{
    public void Execute() { IoC.Resolve<ICommand>("IoC.Register", "Actions.Start", (object[] args) => args.Length == 1 && args[0] is not null ? new StartCommand(IoC.Resolve<IStartable>("Adapters.IStartable", args[0])) : throw new ArgumentException("Expected target.")).Execute(); }

}
