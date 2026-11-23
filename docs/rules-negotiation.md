# rules-negotiation

## 1. Назначение модуля
Модуль разбирает текст «Ключ = значение», проверяет типы, обязательные правила,
диапазоны, совместимость версии схемы и требование оружия. Набор правил неизменяемый,
канонический текст упорядочен Ordinal. Менеджер версий хранит текущую схему и подтверждение.
Это локальная подготовка/валидация правил, не сетевой консенсус игроков.

## 2. Полный перечень добавленных C#-файлов и контрактов
- `Core/Negotiation/Adapters/RuleSetAdapter.cs`
- `Core/Negotiation/Infrastructure/CommandRegistrar.cs`
- `Core/Negotiation/Infrastructure/IRulesModule.cs`
- `Core/Negotiation/Schema/IRuleCatalog.cs`
- `Core/Negotiation/Schema/IRuleDefinitionSource.cs`
- `Core/Negotiation/Schema/IRuleParseTask.cs`
- `Core/Negotiation/Schema/IRuleTextParser.cs`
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
- `Core/Negotiation/Versioning/IRuleVersionManager.cs`
- `Core/Negotiation/Versioning/RuleVersion.cs`
- `Core/Negotiation/Versioning/RuleVersionManager.cs`
- `Core/Negotiation/Versioning/RuleVersioningModule.cs`
- `Tests/Negotiation/CommandRegistrarTests.cs`
- `Tests/Negotiation/RuleSetAdapterTests.cs`
- `Tests/Negotiation/RulesNegotiationArchitectureTests.cs`
- `Tests/Negotiation/RulesNegotiationBoundaryTests.cs`
- `Tests/Negotiation/RulesSchemaTests.cs`
- `Tests/Negotiation/RulesValidationTests.cs`
- `Tests/Negotiation/RulesVersioningTests.cs`

Публичные типы: `RuleSetAdapter`, `CommandRegistrar`, `IRulesModule`, `IRuleCatalog`, `IRuleDefinitionSource`, `IRuleParseTask`, `IRuleTextParser`, `ParseResult`, `ParseRulesCommand`, `ProjectileRulesSource`, `RuleCatalog`, `RuleDefinition`, `RuleKind`, `RuleParseTask`, `RuleSet`, `RuleSetBuilder`, `RuleTextParser`, `RuleValue`, `RulesSchemaModule`, `CheckedRules`, `CompositeRuleValidator`, `IRuleValidationTask`, `IRuleValidator`, `IRuleValidatorSource`, `KnownRulesValidator`, `ParseAndValidateTask`, `RangeValidator`, `RequiredRulesValidator`, `RuleValidationTask`, `RulesValidationModule`, `SchemaVersionValidator`, `StandardValidatorsSource`, `ValidateRulesCommand`, `ValidationResult`, `WeaponRequiredValidator`, `ConfirmRulesCommand`, `IRuleConfirmation`, `IRuleVersionManager`, `RuleVersion`, `RuleVersionManager`, `RuleVersioningModule`.
Структура Вики сохранена: Core/Negotiation/{Infrastructure,Schema,Validation,Versioning,Adapters}
и Tests/Negotiation. Определения правил расширяются IRuleDefinitionSource, проверки —
IRuleValidatorSource/IRuleValidator без правки парсера и команд.

## 3. Поток выполнения, IoC и внешние зависимости
Регистрация в Scope игры: RulesSchemaModule.Register, затем RulesValidationModule.Register;
RuleVersioningModule.Register подключается отдельно. Канонический SpaceBattle.Lib.IoC из dev:
IoC.Register и Scopes.New/Current/Current.Set. Второго контейнера нет.
- Rules.Catalog — один RuleCatalog на регистрацию; Rules.Parser — фабрика парсера.
- Rules.Parse(text) выполняет ParseRulesCommand и возвращает ParseResult.
- Rules.Validator — CompositeRuleValidator из источников текущего каталога.
- Rules.Validate(ruleSet) выполняет ValidateRulesCommand, возвращает ValidationResult.
- Rules.ParseAndValidate(text) выполняет базовый MacroCommand: ParseRulesCommand,
  ValidateRulesCommand; CheckedRules сохраняет первичные ошибки разбора.
- Rules.Versioning.Manager(initialSchema) — один IRuleVersionManager на регистрацию.
  Первый resolve требует ровно RuleSet; дальнейшие возвращают существующий экземпляр.
- Rules.Versioning.Confirm — возвращает ConfirmRulesCommand для действующего менеджера;
  до инициализации менеджера отклоняется, разрешение команды не меняет подтверждение.
- CommandRegistrar сканирует только три доменных namespace модуля. Ключи
  Rules.Commands.ParseRules, Rules.Commands.ValidateRules, Rules.Commands.ConfirmRules;
  аргумент фабрики — соответствующий узкий контекст. Чужие команды не регистрируются.
Системный Commands.Macro не переопределяется. Внешние зависимости: ICommand, IGameItem,
MacroCommand и Scope/IoC из dev. Адаптер RuleSetAdapter только читает; SetProperty запрещён.

## 4. Навигация по тестам и результаты
- RulesSchemaTests (+ EdgeCaseCoverageTests): текст, комментарии, CRLF, неизвестные/повторные
  ключи, пустой ввод, null, типы, NaN/Infinity, культура, сортировка, независимость builder,
  расширение схемы и изоляция Scope.
- RulesValidationTests: границы диапазонов, дробный Integer, неизвестные/отсутствующие
  правила, несовпадение типов/версии, отключённое оружие, агрегация ошибок, Macro/OCP.
- RulesVersioningTests: создание, обновление, подтверждение и IoC-регистрация.
- RuleSetAdapterTests и CommandRegistrarTests: свойства адаптера и фабрика команды.
- RulesNegotiationBoundaryTests: null-зависимости, недостающие аргументы, промежуточный
  Outcome, повторный разбор сбрасывает прежнюю валидацию; версии 1→2→3, сохранение истории,
  переполнение без мутации, scoped lifetime, отказ до инициализации, повторное подтверждение.
- RulesNegotiationArchitectureTests: общий ArchitectureContractAssert для всех трёх команд.
23.11.2026: dotnet restore SpaceBattle.sln; Release -warnaserror --no-restore —
0 ошибок, 0 предупреждений. xUnit Release --no-build с XPlat Code Coverage:
137/137, 0 пропусков/падений. SpaceBattle.Lib: 474/474 строк, 276/276 ветвей,
**100% Line Rate / 100% Branch Rate**, без исключений классов. Coverage удалён после XML.
Общая сборка dev + всех 14 модулей без merge: 0 ошибок/предупреждений,
389/389 тестов, 0 пропусков. Временные Git-снимки исходников удалены.

## 5. «Отче наш», адаптация dev и будущая интеграция
Rebase сохранил оба исходных коммита Вики. Ветка изначально не использовала IIoc, но имела
собственные Infrastructure.IoC/IocScope; они и тесты отдельного контейнера удалены.
Регистрации/тесты переведены на базовый контейнер, общие файлы dev не менялись.
Diff относительно dev — только Added. Имена типов сверены с dev и 13 фича-ветками.
ParseRulesCommand, ValidateRulesCommand, ConfirmRulesCommand имеют один узкий интерфейс,
null guard и void Execute, без прямого Resolve. ConfirmRulesCommand зависит только от
IRuleConfirmation, а не от конкретного менеджера. Конкретных игровых сущностей нет.
У CommandRegistrar модульный префикс и ограничение сканирования. Убраны глобальный Root
и второй ThreadLocal; immutable ValidationResult.Valid не является mutable Singleton.
RuleVersionManager теперь сохраняет монотонный номер при нескольких обновлениях;
checked-переполнение и null отвергаются до замены состояния. Подтверждается действующий
менеджер, а не временный объект во время Resolve. При повторном parse старый validation
сбрасывается. Остальные доменные алгоритмы и имена сохранены.
IoC-тесты используют IocFixture с Dispose, один тест явно проверяет дочернее наследование.
ThreadLocal не переносится через await. Менеджер версий, builder, контексты команд и
регистрации предназначены для последовательного игрового исполнения; общий доступ
между потоками требует внешней сериализации. Модуль не обещает атомарность макросов,
доставку сообщений, доверенность источника правил или согласие нескольких клиентов.
Интеграция должна сначала валидировать правила, затем обновить менеджер/получить
подтверждение в Scope игры; транспорт, авторизация, replay и durable storage — снаружи.
