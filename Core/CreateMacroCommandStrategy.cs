namespace SpaceBattle.Lib;
public sealed class CreateMacroCommandStrategy
{
    private readonly string _commandSpec;
    private readonly IIoc _ioc;
    public CreateMacroCommandStrategy(string commandSpec, IIoc ioc)
    { ArgumentException.ThrowIfNullOrWhiteSpace(commandSpec); ArgumentNullException.ThrowIfNull(ioc); _commandSpec = commandSpec; _ioc = ioc; }
    public ICommand Resolve(params object[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Length == 0 || args[0] is null) throw new ArgumentException("Expected target.");
        var commands = _ioc.Resolve<string[]>(_commandSpec).Select(key => _ioc.Resolve<ICommand>(key, args[0])).ToArray();
        return _ioc.Resolve<ICommand>("Commands.Macro", (object)commands);
    }
}
