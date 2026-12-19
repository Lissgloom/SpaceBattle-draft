namespace SpaceBattle.Lib;
public sealed class CreateMacroCommandStrategy
{
    private readonly string _commandSpec;
    public CreateMacroCommandStrategy(string commandSpec)
    { ArgumentException.ThrowIfNullOrWhiteSpace(commandSpec); _commandSpec = commandSpec; }
    public ICommand Resolve(params object[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Length != 1 || args[0] is null) throw new ArgumentException("Expected exactly one target.");
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        if (scope.SnapshotContext is MacroBuildContext { IsActive: true } active)
            return Build(active, scope, args[0]);
        var context = new MacroBuildContext();
        var pinned = scope.PinForMacro(context);
        ICommand result = null!;
        new InSeparateScopeCommand(new ActionCommand(() => result = Build(context, pinned, args[0])), pinned).Execute();
        return result;
    }

    private ICommand Build(MacroBuildContext context, Scope scope, object target) =>
        context.Build(_commandSpec, () =>
        {
            var commands = IoC.Resolve<string[]>(_commandSpec).Select(key => IoC.Resolve<ICommand>(key, target)).ToArray();
            var command = IoC.Resolve<ICommand>("Commands.Macro", (object)commands);
            return scope.HasPinnedRedirect && command is MacroCommand macro ? macro.WithScope(scope) : command;
        });
}
