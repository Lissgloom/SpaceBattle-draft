namespace SpaceBattle.Lib.Negotiation.Versioning;
public sealed class RuleConfirmationContext : IRuleConfirmation
{
    private readonly IRuleVersionManager _manager;
    public int ExpectedVersion { get; }
    public RuleConfirmationContext(IRuleVersionManager manager)
    {
        _manager = manager ?? throw new ArgumentNullException(nameof(manager));
        ExpectedVersion = manager.Current.Version;
    }
    public void Confirm(int expectedVersion) => _manager.Confirm(expectedVersion);
}
