using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Узкий интерфейс для команды проверки.
public interface IRuleValidationTask
{
    RuleSet? RuleSet { get; }
    IRuleValidator Validator { get; }
    void SetResult(ValidationResult result);
}


