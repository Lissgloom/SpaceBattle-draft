namespace SpaceBattle.Lib.Negotiation.Versioning;
public sealed class RuleVersion
{
    public int Version { get; }
    public bool IsConfirmed { get; }
    public Schema.RuleSet Schema { get; }
    public RuleVersion(Schema.RuleSet schema, int version = 1, bool isConfirmed = false)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        Schema = schema;
        Version = version;
        IsConfirmed = isConfirmed;
    }
}
