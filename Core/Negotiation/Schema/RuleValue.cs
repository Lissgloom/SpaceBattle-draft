namespace SpaceBattle.Lib.Negotiation.Schema;
public readonly record struct RuleValue(RuleKind Kind, double Number, bool Flag, IRuleValueCodec Codec, string Text = "")
{
    public long? IntegerNumber { get; private init; }

    public static RuleValue OfInteger(long value) => FromInteger(value, new NumericRuleValueCodec(true));

    internal static RuleValue FromInteger(long value, IRuleValueCodec codec) =>
        new(RuleKind.Integer, value, false, codec) { IntegerNumber = value };

    internal void RequireCodec(string name)
    {
        if (Codec is null) throw new ArgumentException($"Rule '{name}' has no value codec.", nameof(name));
    }

    public static RuleValue OfNumber(double value) => new(RuleKind.Number, value, false, new NumericRuleValueCodec(false));
    public static RuleValue OfInteger(double value) => new(RuleKind.Integer, value, false, new NumericRuleValueCodec(true));
    public static RuleValue OfBoolean(bool value) => new(RuleKind.Boolean, 0, value, new BooleanRuleValueCodec());
    public override string ToString() => Codec.Format(this);
}
