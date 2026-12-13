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
- `Core/Negotiation/Versioning/MultiPartyRuleAgreement.cs`
- `Core/Negotiation/Versioning/ApplyConfirmedRulesCommand.cs`

**Tests**

- `Tests/Negotiation/CommandRegistrarTests.cs`
- `Tests/Negotiation/RuleSetAdapterTests.cs`
- `Tests/Negotiation/RulesNegotiationArchitectureTests.cs`
- `Tests/Negotiation/RulesNegotiationBoundaryTests.cs`
- `Tests/Negotiation/RulesNegotiationSafetyTests.cs`
- `Tests/Negotiation/RulesSchemaTests.cs`
- `Tests/Negotiation/RulesValidationTests.cs`
- `Tests/Negotiation/RulesVersioningTests.cs`
- `Tests/Negotiation/RuleAgreementTests.cs`

## 3. Поток выполнения, IoC и Scope

1. Парсер и каталог разбирают `Ключ = значение` через кодеки.
2. Валидаторы проверяют версию схемы, известность, обязательность, детали диапазона и ограничения оружия.
3. Менеджер принимает проверенную схему, повышает версию и сбрасывает подтверждение; команда подтверждает захваченную версию, стартовый допуск требует текущую подтверждённую версию.

Регистрировать schema → validation → versioning: `Rules.Catalog`, `Rules.Parser`, `Rules.Parse`, `Rules.Validator`, `Rules.Validate`, `Rules.ParseAndValidate`, `Rules.Versioning.Manager`, `Rules.Versioning.Confirm`, `Rules.Versioning.StartAdmission`, `Rules.Versioning.Apply`. Каждый модуль публикует один пакет и отклоняет локальные коллизии целиком. `CommandRegistrar` аналогично публикует `Rules.Commands.ParseRules`, `Rules.Commands.ValidateRules`, `Rules.Commands.ConfirmRules`, `Rules.Commands.ApplyConfirmedRules`. `Rules.Parse` и `Rules.ParseAndValidate` требуют строку, `Rules.Validate` и `Rules.Versioning.Manager` — `RuleSet` даже при повторном разрешении. Хост регистрирует менеджер отдельно для каждой игры. `Rules.Versioning.Apply` принимает `IRuleStartAdmission` и положительный номер версии, захватывает текущий Scope и единожды публикует `Rules.Active.Set` и read-only `Rules.Active.Adapter`. Повторная публикация в тот же Scope отклоняется без изменений.

## 4. Тесты и проверенные сценарии

Исторический Release-снимок `aaffb87c3d4abea60cbfe4a08c04afc56225f6f2` (см. прежний аудит README): **205 тестов**, без падений и пропусков; `-warnaserror` 0/0; `SpaceBattle.Lib` Line 830/830, Branch 487/487. Этот docs-only коммит не включает новый прогон.

Проверены числовые границы, обязательность, отказы схемы, stale confirmation, раздельные менеджеры Scope, пользовательский кодек, неизменяемость и канонизация `SpaceBattle.Rules/1` с длинами в UTF-16 и порядком Ordinal.

Тесты проверяют отказ при подтверждении устаревшей ревизии (stale confirmation) и конкурентное обновление схемы.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** парсинг, валидация, голосование и read-only адаптер разделены. `MultiPartyRuleAgreement` подтверждает ревизию только по голосам всех обязательных участников; смена схемы сбрасывает голоса, а последний голос за устаревшую ревизию отклоняется. Допуск удерживает версию на время синхронной публикации, поэтому обновление не может вклиниться между проверкой и записью. Публикация не должна вызывать обратно согласование или блокировать другие потоки. Хост удостоверяет ID голосующего. Durable-история не ведётся.

- **Зачем ожидаемая версия?** Запоздавшая команда не подтверждает более свежий набор правил.
- **Как добавить пользовательский тип?** Доверенный детерминированный `IRuleValueCodec` в `RuleDefinition` с `RuleKind.Custom`.
- **Почему канонизация не склейка строк?** Префиксы длин отделяют ключ, вид, ID кодека и payload, даже если значение содержит перевод строки.

[F-P2-09] Activate only the confirmed revision and exact rules snapshot in an isolated scope.
