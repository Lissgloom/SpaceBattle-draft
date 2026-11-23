namespace SpaceBattle.Lib.Negotiation.Versioning
{
    public sealed class RuleVersion
    {
        public int Version { get; private set; } = 1;
        public bool IsConfirmed { get; private set; } = false;
        public Schema.RuleSet Schema { get; }

        public RuleVersion(Schema.RuleSet schema)
        {
            Schema = schema;
        }

        public void Confirm() => IsConfirmed = true;
        
        public void IncrementVersion()
        {
            Version++;
            IsConfirmed = false; // Сброс подтверждения при изменении
        }
    }
}

