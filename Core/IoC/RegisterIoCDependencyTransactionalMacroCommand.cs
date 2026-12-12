namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyTransactionalMacroCommand : ICommand
{
    public const string Key = "Commands.TransactionalMacro";

    public void Execute() => IoC.Resolve<ICommand>("IoC.Register", Key, Create).Execute();

    public static TransactionalMacroCommand Create(object[] args) =>
        new(args is [IEnumerable<ITransactionalOperation> operations] ? operations
            : throw new ArgumentException($"{Key} expects one sequence of transactional operations.", nameof(args)));
}