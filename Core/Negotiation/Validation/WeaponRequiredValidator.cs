using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Противоречие: игровое ядро требует оружие (RuleSchema.WeaponRequired = true), а правила его отключают.
public sealed class WeaponRequiredValidator : IRuleValidator
{
    public ValidationResult Validate(RuleSet ruleSet)
    {
        if (ruleSet.TryGet("HasWeapon", out var value) && value.Kind == RuleKind.Boolean && !value.Flag)
            return ValidationResult.Failed(new[] { "Weapon is required: 'HasWeapon' must be true" });

        return ValidationResult.Valid;
    }
}


