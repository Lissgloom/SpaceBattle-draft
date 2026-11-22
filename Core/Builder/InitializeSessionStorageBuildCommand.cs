namespace SpaceBattle.Lib;

public sealed class InitializeSessionStorageBuildCommand : ICommand
{
    private readonly ISessionStorageBuildable _target;
    public InitializeSessionStorageBuildCommand(ISessionStorageBuildable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { _target.InitializeStorage(); }
}
