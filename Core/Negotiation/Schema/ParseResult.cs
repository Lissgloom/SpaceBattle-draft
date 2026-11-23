using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Результат разбора текста: либо RuleSet, либо список ошибок. Ожидаемые отказы — не исключения.
public sealed class ParseResult
{
    public RuleSet? RuleSet { get; }
    public IReadOnlyList<string> Errors { get; }
    public bool IsSuccess => RuleSet is not null && Errors.Count == 0;

    private ParseResult(RuleSet? ruleSet, IReadOnlyList<string> errors)
    {
        RuleSet = ruleSet;
        Errors = errors;
    }

    public static ParseResult Success(RuleSet ruleSet) => new(ruleSet, Array.Empty<string>());

    public static ParseResult Failure(IEnumerable<string> errors) => new(null, errors.ToList().AsReadOnly());
}
