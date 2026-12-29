namespace SpaceBattle.Lib.Negotiation.Schema;
public readonly record struct RuleValue(RuleKind Kind, double Number, bool Flag, IRuleValueCodec Codec, string Text = "")
{
    private readonly double _number = Number;
    public RuleKind Kind { get; } = Kind;
    public long? IntegerNumber { get; private init; } = ExactInteger(Kind, Number);

    public RuleValue(RuleKind Kind, long Number, bool Flag, IRuleValueCodec Codec, string Text = "")
        : this(Kind, 0d, Flag, Codec, Text)
    {
        _number = Number;
        if (Kind == RuleKind.Integer) IntegerNumber = Number;
    }

    public double Number
    {
        get => _number;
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
        new(RuleKind.Integer, value, false, codec);

    internal void EnsureCanonicalizable(string name)
    {
        NegotiationGuard.RejectArgument(name == "SchemaVersion", "SchemaVersion is reserved.", nameof(name));
        ArgumentException Invalid(Exception? cause = null) =>
            new($"Rule '{name}' cannot be written in canonical form.", nameof(name), cause);
        if (Codec is null || !Enum.IsDefined(Kind) ||
            Kind == RuleKind.Integer && (IntegerNumber is not long exact || Number != (double)exact))
            throw Invalid();
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(Codec.TypeId);
            RuleDefinition.RequireCompatible(Kind, Codec.TypeId, name);
            ArgumentNullException.ThrowIfNull(Codec.Format(this));
        }
        catch (Exception error) { throw Invalid(error); }
    }

    public static RuleValue OfNumber(double value) => new(RuleKind.Number, value, false, new RealRuleValueCodec());
    public static RuleValue OfInteger(double value) => new(RuleKind.Integer, value, false, new IntegerRuleValueCodec());
    public static RuleValue OfBoolean(bool value) => new(RuleKind.Boolean, 0, value, new BooleanRuleValueCodec());
    public override string ToString() => Codec?.Format(this) ?? string.Empty;
}
