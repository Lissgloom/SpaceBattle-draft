namespace SpaceBattle.Lib.Negotiation.Versioning
{
    public interface IRuleVersionManager : IRuleConfirmation
    {
        RuleVersion Current { get; }
        void UpdateSchema(Schema.RuleSet newSchema);
    }
}

