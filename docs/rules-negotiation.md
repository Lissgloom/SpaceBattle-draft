# rules-negotiation

## 1. Назначение и связь с `С пар`

`2) 25.09.md` и `7) 26.10.md` (различные правила игр), `8) 06.11.md` (SOLID и фабричные паттерны). Локальная проверка и подтверждение правил — прикладное расширение этих принципов, а не реализация сетевого консенсуса из конспекта.

## 2. Состав модуля

**Core**

- `Core/Negotiation/Adapters/RuleSetAdapter.cs`
- `Core/Negotiation/Infrastructure/CommandRegistrar.cs`
- `Core/Negotiation/Infrastructure/IRulesModule.cs`
- `Core/Negotiation/Schema/BooleanRuleValueCodec.cs`
- `Core/Negotiation/Schema/IRuleCatalog.cs`
- `Core/Negotiation/Schema/IRuleDefinitionSource.cs`
- `Core/Negotiation/Schema/IRuleParseTask.cs`
- `Core/Negotiation/Schema/IRuleTextParser.cs`
- `Core/Negotiation/Schema/IRuleValueCodec.cs`
- `Core/Negotiation/Schema/NumericRuleValueCodec.cs`
- `Core/Negotiation/Schema/ParseResult.cs`
- `Core/Negotiation/Schema/ParseRulesCommand.cs`
- `Core/Negotiation/Schema/ProjectileRulesSource.cs`
- `Core/Negotiation/Schema/RuleCatalog.cs`
- `Core/Negotiation/Schema/RuleDefinition.cs`
- `Core/Negotiation/Schema/RuleKind.cs`
- `Core/Negotiation/Schema/RuleParseTask.cs`
- `Core/Negotiation/Schema/RuleSet.cs`
- `Core/Negotiation/Schema/RuleSetBuilder.cs`
- `Core/Negotiation/Schema/RuleTextParser.cs`
- `Core/Negotiation/Schema/RuleValue.cs`
- `Core/Negotiation/Schema/RulesSchemaModule.cs`
- `Core/Negotiation/Validation/CheckedRules.cs`
- `Core/Negotiation/Validation/CompositeRuleValidator.cs`
- `Core/Negotiation/Validation/IRuleValidationTask.cs`
- `Core/Negotiation/Validation/IRuleValidator.cs`
- `Core/Negotiation/Validation/IRuleValidatorSource.cs`
- `Core/Negotiation/Validation/KnownRulesValidator.cs`
- `Core/Negotiation/Validation/ParseAndValidateTask.cs`
- `Core/Negotiation/Validation/RangeValidator.cs`
- `Core/Negotiation/Validation/RequiredRulesValidator.cs`
- `Core/Negotiation/Validation/RuleValidationTask.cs`
- `Core/Negotiation/Validation/RulesValidationModule.cs`
- `Core/Negotiation/Validation/SchemaVersionValidator.cs`
- `Core/Negotiation/Validation/StandardValidatorsSource.cs`
- `Core/Negotiation/Validation/ValidateRulesCommand.cs`
- `Core/Negotiation/Validation/ValidationResult.cs`
- `Core/Negotiation/Validation/WeaponRequiredValidator.cs`
- `Core/Negotiation/Versioning/ConfirmRulesCommand.cs`
- `Core/Negotiation/Versioning/IRuleConfirmation.cs`
- `Core/Negotiation/Versioning/IRuleStartAdmission.cs`
- `Core/Negotiation/Versioning/IRuleVersionManager.cs`
- `Core/Negotiation/Versioning/RuleConfirmationContext.cs`
- `Core/Negotiation/Versioning/RuleVersion.cs`
- `Core/Negotiation/Versioning/RuleVersionManager.cs`
- `Core/Negotiation/Versioning/RuleVersioningModule.cs`

**Tests**

- `Tests/Negotiation/CommandRegistrarTests.cs`
- `Tests/Negotiation/RuleSetAdapterTests.cs`
- `Tests/Negotiation/RulesNegotiationArchitectureTests.cs`
- `Tests/Negotiation/RulesNegotiationBoundaryTests.cs`
- `Tests/Negotiation/RulesNegotiationSafetyTests.cs`
- `Tests/Negotiation/RulesSchemaTests.cs`
- `Tests/Negotiation/RulesValidationTests.cs`
- `Tests/Negotiation/RulesVersioningTests.cs`

## 3. Поток выполнения, IoC и Scope

. Парсер и каталог разбирают `Ключ = значение` через кодеки.
. Валидаторы проверяют версию схемы, известность, обязательность, детали диапазона и ограничения оружия.
. Менеджер принимает проверенную схему, повышает версию и сбрасывает подтверждение; команда подтверждает захваченную версию, стартовый допуск требует текущую подтверждённую версию.

Регистрировать schema → validation → versioning: `Rules.Catalog`, `Rules.Parser`, `Rules.Parse`, `Rules.Validator`, `Rules.Validate`, `Rules.ParseAndValidate`, `Rules.Versioning.Manager`, `Rules.Versioning.Confirm`, `Rules.Versioning.StartAdmission`. Первый Resolve менеджера принимает `RuleSet`; отдельная регистрация на игру, доступ последовательный. `RuleSetAdapter` предоставляет только чтение.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон **до docs-прохода**: `85a1b43`, **163 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 601/601 · 365/365. Повторный запуск не выполнялся.

Проверены числовые границы, обязательность, отказы схемы, stale confirmation, раздельные менеджеры Scope, пользовательский кодек, неизменяемость и канонизация `SpaceBattle.Rules/1` с длинами в UTF-16 и порядком Ordinal.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** парсинг, валидация, подтверждение и read-only адаптер разделены; источники определений и `IRuleValueCodec` расширяют типы, глобального менеджера нет. **Граница:** `Core/Negotiation/Versioning/RuleVersionManager.cs:25–34` не сериализует конкурентные обновления и подтверждения. `CompositeRuleValidator` — плоский агрегатор одной узкой роли `IRuleValidator`, не ECS. Голосование, ACL участников, durable-история и активация версии на хосте.

- **Зачем ожидаемая версия?** Запоздавшая команда не подтверждает более свежий набор правил.
- **Как добавить пользовательский тип?** Доверенный детерминированный `IRuleValueCodec` в `RuleDefinition` с `RuleKind.Custom`.
- **Почему канонизация не склейка строк?** Префиксы длин отделяют ключ, вид, ID кодека и payload, даже если значение содержит перевод строки.
