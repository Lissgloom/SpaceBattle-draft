namespace SpaceBattle.Lib.Negotiation.Schema;
public sealed record RuleDefinition(string Key, RuleKind Kind, bool Required = true,
    double? Min = null, double? Max = null, IRuleValueCodec? Codec = null)
{
    internal static void RequireCompatible(RuleKind kind, string typeId, string name) =>
        NegotiationGuard.RejectArgument(
            kind == RuleKind.Integer && typeId == "number" || kind == RuleKind.Number && typeId == "integer",
            $"Rule '{name}' cannot use codec '{typeId}' for {kind}.", nameof(name));

    public IRuleValueCodec ValueCodec => Codec ?? Kind switch
    {
        RuleKind.Number => new RealRuleValueCodec(),
        RuleKind.Integer => new IntegerRuleValueCodec(),
        RuleKind.Boolean => new BooleanRuleValueCodec(),
        _ => throw new InvalidOperationException("A custom kind requires a codec.")
    };
}
