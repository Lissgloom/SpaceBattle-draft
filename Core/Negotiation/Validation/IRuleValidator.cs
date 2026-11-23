using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

public interface IRuleValidator
{
    ValidationResult Validate(RuleSet ruleSet);
}


