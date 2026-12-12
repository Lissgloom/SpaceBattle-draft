namespace SpaceBattle.Lib;
public sealed class CreateMacroCommandStrategy
{
    private const int MaxDepth = 64;
    private readonly string _commandSpec;
    public CreateMacroCommandStrategy(string commandSpec)
    { ArgumentException.ThrowIfNullOrWhiteSpace(commandSpec); _commandSpec = commandSpec; }
    public ICommand Resolve(params object[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Length != 1 || args[0] is null) throw new ArgumentException("Expected exactly one target.");
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        if (scope.MacroPath is { Count: > 0 }) return Build(scope, args[0]);
        var pinned = scope.PinForMacro();
        ICommand result = null!;
        new InSeparateScopeCommand(new ActionCommand(() => result = Build(pinned, args[0])), pinned).Execute();
        return result;
    }

    private ICommand Build(Scope scope, object target)
    {
        var path = scope.MacroPath!;
        if (path.Contains(_commandSpec, StringComparer.Ordinal))
            throw new InvalidOperationException($"Macro cycle: {string.Join(" -> ", path.Append(_commandSpec))}.");
        if (path.Count >= MaxDepth)
            throw new InvalidOperationException($"Macro depth exceeds {MaxDepth}: {string.Join(" -> ", path.Append(_commandSpec))}.");

        path.Add(_commandSpec);
        try
        {
            var commands = IoC.Resolve<string[]>(_commandSpec).Select(key => IoC.Resolve<ICommand>(key, target)).ToArray();
            var command = IoC.Resolve<ICommand>("Commands.Macro", (object)commands);
            return scope.HasPinnedRedirect && command is MacroCommand macro ? macro.WithScope(scope) : command;
        }
        finally { path.RemoveAt(path.Count - 1); }
    }
}
