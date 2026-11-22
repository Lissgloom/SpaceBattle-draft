namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyActionsStartCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencyActionsStartCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute() { Ioc.Resolve<ICommand>("IoC.Register", "Actions.Start", (object[] args) => args.Length == 1 && args[0] is not null ? new StartCommand(Ioc.Resolve<IStartable>("Adapters.IStartable", args[0])) : throw new ArgumentException("Expected target.")).Execute(); }

}
