namespace SpaceBattle.Lib.Negotiation.Schema;

// Описание одного допустимого правила: ключ, тип, обязательность и границы (границы проверяет ветка validation).
public sealed record RuleDefinition(
    string Key,
    RuleKind Kind,
    bool Required = true,
    double? Min = null,
    double? Max = null);


