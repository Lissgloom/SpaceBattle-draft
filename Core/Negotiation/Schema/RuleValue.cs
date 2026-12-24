namespace SpaceBattle.Lib.Negotiation.Schema;
public readonly record struct RuleValue(RuleKind Kind, double Number, bool Flag, IRuleValueCodec Codec, string Text = "")
{
    private readonly double _number = Number;
    public RuleKind Kind { get; } = Kind;
    public long? IntegerNumber { get; private init; } = ExactInteger(Kind, Number);
    public double Number
    {
        get => (double?)IntegerNumber ?? _number;
        init
        {
            NegotiationGuard.RejectArgument(IntegerNumber is long exact && value != (double)exact,
                "Number conflicts with the exact integer.", nameof(value));
            _number = value;
        }
    }

    private static long? ExactInteger(RuleKind kind, double number)
    {
        if (kind != RuleKind.Integer) return null;
        if (!double.IsFinite(number) || Math.Truncate(number) != number ||
            number < -9223372036854775808d || number >= 9223372036854775808d)
            throw new ArgumentException("Value must be an integer in the Int64 range.", nameof(number));
        return checked((long)number);
    }

    public static RuleValue OfInteger(long value) => FromInteger(value, new IntegerRuleValueCodec());

    internal static RuleValue FromInteger(long value, IRuleValueCodec codec) =>
        new(RuleKind.Integer, 0, false, codec) { IntegerNumber = value };

    internal void RequireCodec(string name)
    {
        NegotiationGuard.RejectArgument(Codec is null, $"Rule '{name}' has no value codec.", nameof(name));
    }

    public static RuleValue OfNumber(double value) => new(RuleKind.Number, value, false, new RealRuleValueCodec());
    public static RuleValue OfInteger(double value) => new(RuleKind.Integer, value, false, new IntegerRuleValueCodec());
    public static RuleValue OfBoolean(bool value) => new(RuleKind.Boolean, 0, value, new BooleanRuleValueCodec());
    public override string ToString() => Codec.Format(this);
}
