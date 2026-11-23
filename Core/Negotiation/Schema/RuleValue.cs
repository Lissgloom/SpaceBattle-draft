using System.Globalization;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Типизированное значение правила. Для Integer/Number используется Number, для Boolean — Flag.
public readonly record struct RuleValue(RuleKind Kind, double Number, bool Flag)
{
    public static RuleValue OfNumber(double value) => new(RuleKind.Number, value, false);
    public static RuleValue OfInteger(double value) => new(RuleKind.Integer, value, false);
    public static RuleValue OfBoolean(bool value) => new(RuleKind.Boolean, 0, value);

    public override string ToString() =>
        Kind == RuleKind.Boolean
            ? (Flag ? "true" : "false")
            : Number.ToString("R", CultureInfo.InvariantCulture);
}


