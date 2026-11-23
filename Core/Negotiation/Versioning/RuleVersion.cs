namespace SpaceBattle.Lib.Negotiation.Versioning
{
    public sealed class RuleVersion
    {
        public int Version { get; private set; } = 1;
        public bool IsConfirmed { get; private set; } = false;
        public Schema.RuleSet Schema { get; }

        public RuleVersion(Schema.RuleSet schema, int version = 1)
        {
            ArgumentNullException.ThrowIfNull(schema);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
            Schema = schema;
            Version = version;
        }

        public void Confirm() => IsConfirmed = true;
        
        public void IncrementVersion()
        {
            Version = checked(Version + 1);
            IsConfirmed = false; // Сброс подтверждения при изменении
        }
    }
}

