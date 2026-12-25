using System.Globalization;

namespace SpaceBattle.Lib.Negotiation.Schema;

public sealed class NumericRuleValueCodec : IRuleValueCodec
{
    private readonly IRuleValueCodec _codec;

    public NumericRuleValueCodec(bool integer)
    {
        if (integer) _codec = new IntegerRuleValueCodec();
        else _codec = new RealRuleValueCodec();
    }

    public string TypeId => _codec.TypeId;
    public bool IsNumeric => _codec.IsNumeric;

    public bool TryParse(string text, out RuleValue value, out string error)
    {
        if (!_codec.TryParse(text, out value, out error)) return false;
        value = value with { Codec = this };
        return true;
    }

    public string Format(RuleValue value) => _codec.Format(value);
}

internal sealed class IntegerRuleValueCodec : IRuleValueCodec
{
    public string TypeId => "integer";
    public bool IsNumeric => true;

    public bool TryParse(string text, out RuleValue value, out string error)
    {
        if (text.AsSpan().ContainsAnyExcept("0123456789+- \t\r\n\v\f") ||
            !long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var exact))
        {
            value = default;
            error = "must be an integer in the Int64 range";
            return false;
        }
        value = RuleValue.FromInteger(exact, this);
        error = string.Empty;
        return true;
    }

    public string Format(RuleValue value) =>
        value.IntegerNumber!.Value.ToString(CultureInfo.InvariantCulture);
}

internal sealed class RealRuleValueCodec : IRuleValueCodec
{
    public string TypeId => "number";
    public bool IsNumeric => true;

    public bool TryParse(string text, out RuleValue value, out string error)
    {
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
        {
            value = default;
            error = "must be a finite number";
            return false;
        }
        value = new RuleValue(RuleKind.Number, number, false, this);
        error = string.Empty;
        return true;
    }

    public string Format(RuleValue value) => value.Number.ToString("R", CultureInfo.InvariantCulture);
}
