namespace SpaceBattle.Lib.Negotiation.Schema;
// Codecs and their payloads must be immutable; custom definitions supply their codec.
public interface IRuleValueCodec
{
    string TypeId { get; }
    bool IsNumeric { get; }
    bool TryParse(string text, out RuleValue value, out string error);
    string Format(RuleValue value);
}
