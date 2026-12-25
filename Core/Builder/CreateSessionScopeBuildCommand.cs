namespace SpaceBattle.Lib;

public sealed class CreateSessionScopeBuildCommand : ICommand
{
    private readonly ISessionScopeBuildable _target;
    public CreateSessionScopeBuildCommand(ISessionScopeBuildable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { _target.CreateScope(); }
}
