namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyShootCommand : ICommand
{
    public void Execute()
    {
        var registry = new ProjectileRegistry();
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            ["Shooting.Registry"] = args => args is [] ? registry
                : throw new ArgumentException("Shooting.Registry expects no arguments.", nameof(args)),
            ["Shooting.Initializer"] = args => args is [Guid id] ? new ProjectileInitializer(registry, id)
                : throw new ArgumentException("Shooting.Initializer expects one GUID.", nameof(args)),
            ["Commands.Fire"] = args => args is [{ } target] ? new FireCommand(IoC.Resolve<IShootable>("Adapters.IShootable", target))
                : throw new ArgumentException("Commands.Fire expects one non-null target.", nameof(args))
        }, rejectExisting: true).Execute();
    }
}