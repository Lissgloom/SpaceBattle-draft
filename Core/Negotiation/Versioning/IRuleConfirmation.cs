namespace SpaceBattle.Lib.Negotiation.Versioning;
public interface IRuleConfirmation
{
    int ExpectedVersion { get; }
    void Confirm(int expectedVersion);
}
