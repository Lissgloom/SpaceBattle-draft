using System.Globalization;
namespace SpaceBattle.Lib.Negotiation.Schema;
public sealed class NumericRuleValueCodec(bool integer) : IRuleValueCodec
{
    public string TypeId => integer ? "integer" : "number";
    public bool IsNumeric => true;
    public bool TryParse(string text, out RuleValue value, out string error)
    {
        value = default;
        if (integer)
        {
            if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var exact))
            {
                error = "must be an integer in the Int64 range";
                return false;
            }
            value = RuleValue.FromInteger(exact, this);
        }
        else
        {
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
            {
                error = "must be a finite number";
                return false;
            }
            value = new RuleValue(RuleKind.Number, number, false, this);
        }
        error = string.Empty;
        return true;
    }

    public string Format(RuleValue value) =>
        value.IntegerNumber?.ToString(CultureInfo.InvariantCulture) ?? value.Number.ToString("R", CultureInfo.InvariantCulture);
}
