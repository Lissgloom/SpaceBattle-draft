namespace SpaceBattle.Lib;

public class RegisterAuthDependenciesCommand : SpaceBattle.Lib.ICommand
{
    private readonly IAuthRepository _repository;
    private readonly IIoc Ioc;

    public RegisterAuthDependenciesCommand(IAuthRepository repository, IIoc ioc)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc;
        _repository = repository;
    }

    public void Execute()
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Authorization.Repository",
            (object[] _) => _repository).Execute();

        RegisterCommand("Authorization.Check", ctx => new CheckPermissionCommand(ctx));
        RegisterCommand("Authorization.Add", ctx => new AddPermissionCommand(ctx));
        RegisterCommand("Authorization.Remove", ctx => new RemovePermissionCommand(ctx));
    }

    private void RegisterCommand(string key, Func<IAuthorizable, SpaceBattle.Lib.ICommand> factory)
    {
        Ioc.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            key,
            (object[] args) =>
            {
                if (args.Length < 1 || args[0] is null)
                {
                    throw new ArgumentException($"Expected non-null arguments for '{key}'.");
                }

                var context = Ioc.Resolve<IAuthorizable>("Adapters.IAuthorizable", args);
                return factory(context);
            }).Execute();
    }
}
