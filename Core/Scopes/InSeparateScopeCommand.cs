namespace SpaceBattle.Lib;
public sealed class InSeparateScopeCommand : ICommand
{
    private readonly ICommand _command;
    private readonly object _scope;
    public InSeparateScopeCommand(ICommand command, object scope)
    { ArgumentNullException.ThrowIfNull(command); ArgumentNullException.ThrowIfNull(scope); _command = command; _scope = scope; }
    public void Execute()
    {
        var previous = IoC.Resolve<object>("Scopes.Current");
        IoC.Resolve<ICommand>("Scopes.Current.Set", _scope).Execute();
        try { _command.Execute(); } finally { IoC.Resolve<ICommand>("Scopes.Current.Set", previous).Execute(); }
    }
}
