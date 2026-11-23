namespace SpaceBattle.Lib.Negotiation.Schema;
public readonly record struct RuleValue(RuleKind Kind, double Number, bool Flag, IRuleValueCodec Codec, string Text = "")
{
    public static RuleValue OfNumber(double value) => new(RuleKind.Number, value, false, new NumericRuleValueCodec(false));
    public static RuleValue OfInteger(double value) => new(RuleKind.Integer, value, false, new NumericRuleValueCodec(true));
    public static RuleValue OfBoolean(bool value) => new(RuleKind.Boolean, 0, value, new BooleanRuleValueCodec());
    public override string ToString() => Codec.Format(this);
}
