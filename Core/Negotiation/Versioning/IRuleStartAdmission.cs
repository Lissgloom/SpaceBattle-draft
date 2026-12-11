namespace SpaceBattle.Lib.Negotiation.Versioning;

public interface IRuleStartAdmission
{
    RuleVersion RequireConfirmed(int expectedVersion);
    void WithConfirmed(int expectedVersion, Action<RuleVersion> activate);
}