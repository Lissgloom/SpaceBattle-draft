namespace SpaceBattle.Lib.Negotiation.Schema;
public interface IRuleValueCodec
{
    string TypeId { get; }
    bool IsNumeric { get; }
    bool TryParse(string text, out RuleValue value, out string error);
    string Format(RuleValue value);
}
