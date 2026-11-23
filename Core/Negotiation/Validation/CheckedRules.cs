using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Итог «разобрать и проверить». RuleSet == null, если текст не удалось разобрать (тогда ошибки разбора в Validation).
public sealed class CheckedRules
{
    public RuleSet? RuleSet { get; }
    public ValidationResult Validation { get; }
    public bool IsAcceptable => RuleSet is not null && Validation.IsValid;

    public CheckedRules(RuleSet? ruleSet, ValidationResult validation)
    {
        RuleSet = ruleSet;
        Validation = validation;
    }
}


