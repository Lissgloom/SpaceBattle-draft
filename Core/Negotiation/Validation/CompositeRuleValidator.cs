using System;
using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Composite: набор проверок ведёт себя как одна. Не прерывается на первой ошибке — собирает все.
public sealed class CompositeRuleValidator : IRuleValidator
{
    private readonly IReadOnlyList<IRuleValidator> _children;

    public CompositeRuleValidator(IEnumerable<IRuleValidator> children)
    {
        if (children is null)
            throw new ArgumentNullException(nameof(children));

        _children = children.ToList();
    }

    public ValidationResult Validate(RuleSet ruleSet)
    {
        var errors = new List<string>();
        foreach (var child in _children)
            errors.AddRange(child.Validate(ruleSet).Errors);

        return errors.Count == 0 ? ValidationResult.Valid : ValidationResult.Failed(errors);
    }
}


