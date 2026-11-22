namespace SpaceBattle.Lib;
public sealed class RegisterIoCDependencyMacroCommand : ICommand
{
    private readonly IIoc _ioc;
    public RegisterIoCDependencyMacroCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); _ioc = ioc; }
    public void Execute() => _ioc.Resolve<ICommand>("IoC.Register", "Commands.Macro", (object[] args) =>
        new MacroCommand(args.Length == 1 && args[0] is IEnumerable<ICommand> commands ? commands : args.OfType<ICommand>().Count() == args.Length && args.Length > 0 ? args.Cast<ICommand>() : throw new ArgumentException("Expected commands."))).Execute();
}
