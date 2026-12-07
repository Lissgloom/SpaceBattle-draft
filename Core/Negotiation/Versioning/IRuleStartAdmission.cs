namespace SpaceBattle.Lib.Negotiation.Versioning;

// Check on the owning actor immediately before starting, and use the returned snapshot.
public interface IRuleStartAdmission
{
    RuleVersion RequireConfirmed(int expectedVersion);
}