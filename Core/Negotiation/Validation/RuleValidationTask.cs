using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public sealed class RuleValidationTask : IRuleValidationTask
{
    public RuleSet? RuleSet { get; }
    public IRuleValidator Validator { get; }
    public ValidationResult? Result { get; private set; }

    public RuleValidationTask(RuleSet? ruleSet, IRuleValidator validator)
    {
        RuleSet = ruleSet;
        Validator = validator ?? throw new ArgumentNullException(nameof(validator));
    }

    public void SetResult(ValidationResult result) => Result = result;
}


