namespace SpaceBattle.Lib.Negotiation.Versioning
{
    public interface IRuleVersionManager
    {
        RuleVersion Current { get; }
        void UpdateSchema(Schema.RuleSet newSchema);
        void ConfirmCurrent();
    }
}

