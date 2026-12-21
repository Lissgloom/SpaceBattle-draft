namespace SpaceBattle.Lib;
[System.ComponentModel.Description("The host binds the game scope, authenticated actor, action and object to the same operation as the decorator, choosing live permissions or a snapshot at the tick boundary.")]
public sealed class RegisterAuthDependenciesCommand : ICommand
{
    private readonly IAuthRepository _repository;
    public RegisterAuthDependenciesCommand(IAuthRepository repository)
    { ArgumentNullException.ThrowIfNull(repository); _repository = repository; }
    public void Execute()
    {
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            ["Authorization.Repository"] = args => args.Length == 0 ? _repository
                : throw new ArgumentException("Expected no arguments.", nameof(args)),
            ["Authorization.Check"] = Factory<IPermissionCheckContext>("Adapters.IPermissionCheckContext", ctx => new CheckPermissionCommand(ctx)),
            ["Authorization.Add"] = Factory<IPermissionAddContext>("Adapters.IPermissionAddContext", ctx => new AddPermissionCommand(ctx)),
            ["Authorization.Remove"] = Factory<IPermissionRemoveContext>("Adapters.IPermissionRemoveContext", ctx => new RemovePermissionCommand(ctx))
        }).Execute();
    }
    private static Func<object[], object> Factory<T>(string adapterKey, Func<T, ICommand> factory) => args =>
        args is [string subject, string target, string action]
            && !string.IsNullOrWhiteSpace(subject) && !string.IsNullOrWhiteSpace(target) && !string.IsNullOrWhiteSpace(action)
            ? factory(IoC.Resolve<T>(adapterKey, args))
            : throw new ArgumentException("Expected three nonblank strings: subject, target and action.", nameof(args));
}
