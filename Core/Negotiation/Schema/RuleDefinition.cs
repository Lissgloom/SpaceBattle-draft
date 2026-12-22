namespace SpaceBattle.Lib.Negotiation.Schema;
public sealed record RuleDefinition(string Key, RuleKind Kind, bool Required = true,
    double? Min = null, double? Max = null, IRuleValueCodec? Codec = null)
{
    public IRuleValueCodec ValueCodec => Codec ?? Domain.DefaultCodec
        ?? throw new InvalidOperationException("A custom kind requires a codec.");

    internal bool AcceptsNumber(RuleValue value) => Domain.Accepts(value);

    private (IRuleValueCodec? DefaultCodec, Func<RuleValue, bool> Accepts) Domain => Kind switch
    {
        RuleKind.Number => (new RealRuleValueCodec(), AcceptAny),
        RuleKind.Integer => (new IntegerRuleValueCodec(), IntegerRuleValueCodec.Accepts),
        RuleKind.Boolean => (new BooleanRuleValueCodec(), AcceptAny),
        _ => (null, AcceptAny)
    };

    private static bool AcceptAny(RuleValue value) => true;
}
