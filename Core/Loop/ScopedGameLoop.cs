namespace SpaceBattle.Lib;

internal sealed class ScopedGameLoop(IGameLoop inner, Scope scope) : IGameLoop
{
    private ICommand? _current;

    public bool CanProceed()
    {
        _current = null;
        return inner.CanProceed();
    }

    public ICommand FetchNext()
    {
        _current = inner.FetchNext();
        return new InSeparateScopeCommand(_current, scope);
    }

    public ICommand HandleError(ICommand? failedCommand, Exception exception)
    {
        ICommand handler = null!;
        var create = new ActionCommand(() => handler = inner.HandleError(_current, exception));
        new InSeparateScopeCommand(create, scope).Execute();
        return new InSeparateScopeCommand(handler, scope);
    }
}
