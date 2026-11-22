namespace SpaceBattle.Lib;

public sealed class PopulateSessionEntitiesBuildCommand : ICommand
{
    private readonly ISessionEntitiesBuildable _target;
    public PopulateSessionEntitiesBuildCommand(ISessionEntitiesBuildable target) { ArgumentNullException.ThrowIfNull(target); _target = target; }
    public void Execute() { _target.PopulateEntities(); }
}
