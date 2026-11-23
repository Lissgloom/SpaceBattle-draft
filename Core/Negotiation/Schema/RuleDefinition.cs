namespace SpaceBattle.Lib.Negotiation.Schema;
public sealed record RuleDefinition(string Key, RuleKind Kind, bool Required = true,
    double? Min = null, double? Max = null, IRuleValueCodec? Codec = null)
{
    // Legacy primitive selection is confined to composition, not the parser/value.
    public IRuleValueCodec ValueCodec => Codec ?? Kind switch
    {
        RuleKind.Number => new NumericRuleValueCodec(false),
        RuleKind.Integer => new NumericRuleValueCodec(true),
        RuleKind.Boolean => new BooleanRuleValueCodec(),
        _ => throw new InvalidOperationException("A custom kind requires a codec.")
    };
}
