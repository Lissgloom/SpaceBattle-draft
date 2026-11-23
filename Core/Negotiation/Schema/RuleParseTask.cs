namespace SpaceBattle.Lib.Negotiation.Schema;

public sealed class RuleParseTask : IRuleParseTask
{
    public string? Text { get; }
    public IRuleTextParser Parser { get; }
    public ParseResult? Result { get; private set; }

    public RuleParseTask(string? text, IRuleTextParser parser)
    {
        Text = text;
        Parser = parser ?? throw new ArgumentNullException(nameof(parser));
    }

    public void SetResult(ParseResult result) => Result = result;
}


