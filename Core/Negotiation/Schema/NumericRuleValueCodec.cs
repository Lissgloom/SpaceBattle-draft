using System.Globalization;
namespace SpaceBattle.Lib.Negotiation.Schema;
public sealed class NumericRuleValueCodec(bool integer) : IRuleValueCodec
{
    public string TypeId => integer ? "integer" : "number";
    public bool IsNumeric => true;
    public bool TryParse(string text, out RuleValue value, out string error)
    {
        value = default;
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
        { error = "must be a finite number"; return false; }
        if (integer && number != Math.Round(number))
        { error = "must be an integer"; return false; }
        value = new RuleValue(integer ? RuleKind.Integer : RuleKind.Number, number, false, this);
        error = string.Empty;
        return true;
    }
    public string Format(RuleValue value) => value.Number.ToString("R", CultureInfo.InvariantCulture);
}
