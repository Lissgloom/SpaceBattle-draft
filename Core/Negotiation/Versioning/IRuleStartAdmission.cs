namespace SpaceBattle.Lib.Negotiation.Versioning;

public interface IRuleStartAdmission
{
    RuleVersion RequireConfirmed(int expectedVersion);
}