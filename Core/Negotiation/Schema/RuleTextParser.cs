using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Текстовый формат: строки "Ключ = значение"; пустые строки и строки с '#' игнорируются.
// Парсер проверяет только структуру и тип. Диапазоны и противоречия проверяет ветка rules-validation.
public sealed class RuleTextParser : IRuleTextParser
{
    private readonly IRuleCatalog _catalog;

    public RuleTextParser(IRuleCatalog catalog) => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    public ParseResult Parse(string? text)
    {
        if (text is null)
            return ParseResult.Failure(new[] { "Text is null" });

        var errors = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var builder = new RuleSetBuilder();
        var lines = text.Split('\n');

        for (var i = 0; i < lines.Length; i++)
        {
            var number = i + 1;
            var line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            var eq = line.IndexOf('=');
            if (eq < 0)
            {
                errors.Add($"Line {number}: expected 'Key = value'");
                continue;
            }

            var key = line.Substring(0, eq).Trim();
            var valueText = line.Substring(eq + 1).Trim();
            if (key.Length == 0)
            {
                errors.Add($"Line {number}: empty key");
                continue;
            }

            if (!_catalog.TryFind(key, out var definition) || definition is null)
            {
                errors.Add($"Line {number}: unknown rule '{key}'");
                continue;
            }

            if (!seen.Add(key))
            {
                errors.Add($"Line {number}: duplicate rule '{key}'");
                continue;
            }

            if (TryParseValue(definition, valueText, out var value, out var error))
                builder.With(key, value);
            else
                errors.Add($"Line {number}: {error}");
        }

        foreach (var definition in _catalog.All)
        {
            if (definition.Required && !seen.Contains(definition.Key))
                errors.Add($"Required rule '{definition.Key}' is missing");
        }

        return errors.Count > 0
            ? ParseResult.Failure(errors)
            : ParseResult.Success(builder.Build(_catalog.SchemaVersion));
    }

    private static bool TryParseValue(RuleDefinition definition, string text, out RuleValue value, out string error)
    {
        value = default;
        error = string.Empty;

        if (definition.Kind == RuleKind.Boolean)
        {
            if (bool.TryParse(text, out var flag))
            {
                value = RuleValue.OfBoolean(flag);
                return true;
            }

            error = $"'{definition.Key}' must be true or false";
            return false;
        }

        // NaN и Infinity парсятся как числа, поэтому отдельно отсекаем нечисловые значения.
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ||
            !double.IsFinite(number))
        {
            error = $"'{definition.Key}' must be a finite number";
            return false;
        }

        if (definition.Kind == RuleKind.Integer)
        {
            if (number != Math.Round(number))
            {
                error = $"'{definition.Key}' must be an integer";
                return false;
            }

            value = RuleValue.OfInteger(number);
            return true;
        }

        value = RuleValue.OfNumber(number);
        return true;
    }
}


