namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyActionsStopCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencyActionsStopCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute() { Ioc.Resolve<ICommand>("IoC.Register", "Actions.Stop", (object[] args) => args.Length == 1 && args[0] is not null ? new StopCommand(Ioc.Resolve<IStoppable>("Adapters.IStoppable", args[0])) : throw new ArgumentException("Expected target.")).Execute(); }

}
