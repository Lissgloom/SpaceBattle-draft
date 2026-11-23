namespace SpaceBattle.Lib.Negotiation.Schema;

// Узкий интерфейс для команды разбора: всё нужное команде приходит через него (в конструкторе команды ровно один параметр).
public interface IRuleParseTask
{
    string? Text { get; }
    IRuleTextParser Parser { get; }
    void SetResult(ParseResult result);
}


