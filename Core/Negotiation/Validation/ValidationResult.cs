using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Результат проверки: пустой список ошибок = правила допустимы. Ожидаемые отказы — не исключения.
public sealed class ValidationResult
{
    public IReadOnlyList<string> Errors { get; }
    public bool IsValid => Errors.Count == 0;

    private ValidationResult(IReadOnlyList<string> errors) => Errors = errors;

    public static ValidationResult Valid { get; } = new(Array.Empty<string>());

    public static ValidationResult Failed(IEnumerable<string> errors) => new(errors.ToList().AsReadOnly());
}
