using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public interface IRuleValidationTask
{
    RuleSet? RuleSet { get; }
    IRuleValidator Validator { get; }
    void SetResult(ValidationResult result);
}


