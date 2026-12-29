namespace SpaceBattle.Lib;

public interface IFatalImpactTarget
{
    bool IsActive { set; }
}

public sealed class DisableOnImpactCommand(IFatalImpactTarget target) : ICommand
{
    private readonly IFatalImpactTarget _target = target ?? throw new ArgumentNullException(nameof(target));

    public void Execute() => _target.IsActive = false;
}