namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyCombatCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterIoCDependencyCombatCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.ApplyDamage", (object[] args) => args.Length == 1 && args[0] is not null ? new ApplyDamageCommand(Ioc.Resolve<IDamageable>("Adapters.IDamageable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.DisableEntity", (object[] args) => args.Length == 1 && args[0] is not null ? new DisableEntityCommand(Ioc.Resolve<IDamageable>("Adapters.IDamageable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Commands.CheckGameOver", (object[] args) => args.Length == 1 && args[0] is not null ? new CheckGameOverCommand(Ioc.Resolve<IGameOverCheckable>("Adapters.IGameOverCheckable", args[0])) : throw new ArgumentException("Expected target.")).Execute();
    }

}
