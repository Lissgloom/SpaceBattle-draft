namespace SpaceBattle.Lib.Negotiation.Schema;
// Codecs and their payloads must be immutable. TypeId names a stable format; Format must
// be deterministic and distinguish all semantically different values of that format.
public interface IRuleValueCodec
{
    string TypeId { get; }
    bool IsNumeric { get; }
    bool TryParse(string text, out RuleValue value, out string error);
    string Format(RuleValue value);
}
