namespace SpaceBattle.Lib;

public sealed class RegisterIoCDependencyTransactionalMacroCommand : ICommand
{
    public void Execute() => IoC.Resolve<ICommand>("IoC.Register", "Commands.TransactionalMacro", static args =>
        new TransactionalMacroCommand(args is [IEnumerable<ITransactionalOperation> operations] ? operations
            : throw new ArgumentException("Expected one sequence of transactional operations.", nameof(args)))).Execute();
}