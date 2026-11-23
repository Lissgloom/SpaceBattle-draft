namespace SpaceBattle.Lib;
public sealed class CreateMacroCommandStrategy
{
    private readonly string _commandSpec;
    public CreateMacroCommandStrategy(string commandSpec)
    { ArgumentException.ThrowIfNullOrWhiteSpace(commandSpec); _commandSpec = commandSpec; }
    public ICommand Resolve(params object[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Length == 0 || args[0] is null) throw new ArgumentException("Expected target.");
        var commands = IoC.Resolve<string[]>(_commandSpec).Select(key => IoC.Resolve<ICommand>(key, args[0])).ToArray();
        return IoC.Resolve<ICommand>("Commands.Macro", (object)commands);
    }
}
