namespace SpaceBattle.Lib;

// The host supplies the context, including the authenticated principal and trusted action metadata.
public sealed class AuthorizedCommandDecorator : ICommand
{
    private readonly CheckPermissionCommand _permission;
    private readonly ICommand _inner;

    public AuthorizedCommandDecorator(ICommand inner, IPermissionCheckContext context)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(context);
        _inner = inner;
        _permission = new CheckPermissionCommand(context);
    }

    public void Execute()
    {
        _permission.Execute();
        _inner.Execute();
    }
}