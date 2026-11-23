namespace SpaceBattle.Lib;
public sealed class InSeparateScopeCommand : ICommand
{
    private readonly ICommand _command;
    private readonly object _scope;
    private readonly IIoc _ioc;
    public InSeparateScopeCommand(ICommand command, object scope, IIoc ioc)
    { ArgumentNullException.ThrowIfNull(command); ArgumentNullException.ThrowIfNull(scope); ArgumentNullException.ThrowIfNull(ioc); _command = command; _scope = scope; _ioc = ioc; }
    public void Execute()
    {
        var previous = _ioc.Resolve<object>("IoC.Scope.Current");
        _ioc.Resolve<ICommand>("IoC.Scope.Current.Set", _scope).Execute();
        try { _command.Execute(); } finally { _ioc.Resolve<ICommand>("IoC.Scope.Current.Set", previous).Execute(); }
    }
}
