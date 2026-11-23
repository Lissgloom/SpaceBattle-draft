using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Общий контекст двух команд макрокоманды «разобрать → проверить»: результат разбора становится входом проверки.
public sealed class ParseAndValidateTask : IRuleParseTask, IRuleValidationTask
{
    private ParseResult? _parse;
    private ValidationResult? _validation;

    public string? Text { get; }
    public IRuleTextParser Parser { get; }
    public IRuleValidator Validator { get; }
    public RuleSet? RuleSet => _parse?.RuleSet;

    public ParseAndValidateTask(string? text, IRuleTextParser parser, IRuleValidator validator)
    {
        Text = text;
        Parser = parser ?? throw new ArgumentNullException(nameof(parser));
        Validator = validator ?? throw new ArgumentNullException(nameof(validator));
    }

    public void SetResult(ParseResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        _parse = result;
        _validation = null;
    }

    public void SetResult(ValidationResult result) => _validation = result;

    // Если разбор не удался — отдаём его ошибки, а не вторичное «RuleSet is null».
    public CheckedRules Outcome =>
        _parse is { IsSuccess: false }
            ? new CheckedRules(null, ValidationResult.Failed(_parse.Errors))
            : new CheckedRules(RuleSet, _validation ?? ValidationResult.Failed(new[] { "Validation was not executed" }));
}


