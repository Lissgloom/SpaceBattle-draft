namespace SpaceBattle.Lib.Negotiation.Schema;
public sealed class BooleanRuleValueCodec : IRuleValueCodec
{
    public string TypeId => "boolean";
    public bool IsNumeric => false;
    public bool TryParse(string text, out RuleValue value, out string error)
    {
        value = default;
        if (!bool.TryParse(text, out var flag))
        { error = "must be true or false"; return false; }
        value = new RuleValue(RuleKind.Boolean, 0, flag, this);
        error = string.Empty;
        return true;
    }
    public string Format(RuleValue value) => value.Flag ? "true" : "false";
}
