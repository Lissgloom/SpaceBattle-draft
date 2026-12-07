namespace SpaceBattle.Lib.Negotiation.Schema;

public interface IRuleParseTask
{
    string? Text { get; }
    IRuleTextParser Parser { get; }
    void SetResult(ParseResult result);
}


