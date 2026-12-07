namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyShootCommand : ICommand
{
    public void Execute()
    {
        var registry = new ProjectileRegistry();
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            ["Shooting.Registry"] = _ => registry,
            ["Shooting.Initializer"] = args => new ProjectileInitializer(
                IoC.Resolve<ProjectileRegistry>("Shooting.Registry"), (Guid)args[0]),
            ["Commands.Fire"] = args => new FireCommand(IoC.Resolve<IShootable>("Adapters.IShootable", args[0]))
        }, rejectExisting: true).Execute();
    }
}