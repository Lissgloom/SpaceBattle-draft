using SpaceBattle.Lib;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Команда проверки правил. Один параметр-интерфейс, внутри нет IoC.Resolve.
public sealed class ValidateRulesCommand : ICommand
{
    private readonly IRuleValidationTask _task;

    public ValidateRulesCommand(IRuleValidationTask task) => _task = task ?? throw new ArgumentNullException(nameof(task));

    public void Execute()
    {
        var ruleSet = _task.RuleSet;
        _task.SetResult(ruleSet is null
            ? ValidationResult.Failed(new[] { "RuleSet is null" })
            : _task.Validator.Validate(ruleSet));
    }
}


