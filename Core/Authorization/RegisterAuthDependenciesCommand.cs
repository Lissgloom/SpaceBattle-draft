namespace SpaceBattle.Lib;
public sealed class RegisterAuthDependenciesCommand : ICommand
{
    private readonly IAuthRepository _repository;
    public RegisterAuthDependenciesCommand(IAuthRepository repository)
    { ArgumentNullException.ThrowIfNull(repository); _repository = repository; }
    public void Execute()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Authorization.Repository", _ => _repository).Execute();
        Register<IPermissionCheckContext>("Authorization.Check", "Adapters.IPermissionCheckContext", ctx => new CheckPermissionCommand(ctx));
        Register<IPermissionAddContext>("Authorization.Add", "Adapters.IPermissionAddContext", ctx => new AddPermissionCommand(ctx));
        Register<IPermissionRemoveContext>("Authorization.Remove", "Adapters.IPermissionRemoveContext", ctx => new RemovePermissionCommand(ctx));
    }
    private static void Register<T>(string key, string adapterKey, Func<T, ICommand> factory)
    {
        IoC.Resolve<ICommand>("IoC.Register", key, args => {
            if (args.Length == 0 || args[0] is null) throw new ArgumentException("Expected target.");
            return factory(IoC.Resolve<T>(adapterKey, args));
        }).Execute();
    }
}
