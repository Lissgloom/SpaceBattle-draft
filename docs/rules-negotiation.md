# rules-negotiation

## 1. Назначение и границы
Модуль локально разбирает текст «Ключ = значение», проверяет правила и подтверждает
конкретную версию набора. Это не сетевой консенсус: доставка, авторизация, согласие
игроков, replay и долговременное хранение находятся за пределами модуля.
Базовые правила: ProjectileSpeed (Number, 0.1..10), ProjectileDamage (Integer, 1..100),
HasWeapon (Boolean); фактические определения задаёт ProjectileRulesSource.
Канонический формат `SpaceBattle.Rules/1` содержит SchemaVersion и правила в порядке Ordinal. Ключ, вид значения, ID кодека и результат кодирования записываются с префиксами длины в единицах UTF-16. Перевод строки внутри значения не может подменить отдельное правило. Кодеки должны выдавать детерминированное представление, различающее разные значения одного типа.

## 2. Полный перечень файлов и точки расширения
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
- `Core/Negotiation/Versioning/IRuleVersionManager.cs`
- `Core/Negotiation/Versioning/RuleConfirmationContext.cs`
- `Core/Negotiation/Versioning/RuleVersion.cs`
- `Core/Negotiation/Versioning/RuleVersionManager.cs`
- `Core/Negotiation/Versioning/RuleVersioningModule.cs`
- `Tests/Negotiation/CommandRegistrarTests.cs`
- `Tests/Negotiation/RuleSetAdapterTests.cs`
- `Tests/Negotiation/RulesNegotiationArchitectureTests.cs`
- `Tests/Negotiation/RulesNegotiationBoundaryTests.cs`
- `Tests/Negotiation/RulesNegotiationSafetyTests.cs`
- `Tests/Negotiation/RulesSchemaTests.cs`
- `Tests/Negotiation/RulesValidationTests.cs`
- `Tests/Negotiation/RulesVersioningTests.cs`

Структура сохранена: Core/Negotiation/{Infrastructure,Schema,Validation,Versioning,Adapters}
и Tests/Negotiation. Определения добавляются через IRuleDefinitionSource,
валидаторы — через IRuleValidatorSource/IRuleValidator. Новый тип значения реализует
IRuleValueCodec (TypeId, IsNumeric, TryParse, Format) и передаётся в RuleDefinition.Codec
с RuleKind.Custom. Парсер и RuleValue не требуют изменения. String-кодек и его
валидация/канонизация показаны в RulesNegotiationSafetyTests. TypeId идентифицирует
совместимый тип; пользовательские кодеки должны быть неизменяемыми и доверенными.
Payload расширения хранится как неизменяемый string; Number/Flag обслуживают примитивы.
Выбор встроенных кодеков сосредоточен в RuleDefinition; ветвления по пользовательским
типам в парсере/форматировании отсутствуют. Числовые ограничения остаются отдельным
валидатором, включая конечность и целочисленность.

## 3. Регистрация, команды и жизненный цикл
Порядок: RulesSchemaModule.Register(), RulesValidationModule.Register(), затем
RuleVersioningModule.Register() в дочернем Scope каждой игры. Rules.Catalog,
Rules.Parser, Rules.Parse, Rules.Validator, Rules.Validate и Rules.ParseAndValidate
предоставляют локальную обработку. Rules.Versioning.Manager впервые разрешается
с начальным RuleSet; последующие обращения возвращают тот же менеджер регистрации.
Отдельная регистрация в каждом игровом Scope обязательна: наследование родительской
фабрики само по себе не создаёт отдельный менеджер. Тест создаёт два независимых
дочерних Scope и проверяет раздельные версии/подтверждения.

Менеджер получает узкий IRuleValidator и проверяет как начальный набор, так и каждое
обновление до замены состояния. Невалидное обновление (например, отрицательная скорость)
выбрасывает ArgumentException и сохраняет прежний снимок. Полнота защиты определяется
зарегистрированной политикой проверки; пустой CompositeRuleValidator допустим только
как явно выбранная политика (например, в тестах механики версий).
Rules.Versioning.Confirm создаёт команду с RuleConfirmationContext: ExpectedVersion
фиксируется при создании контекста. После обновления выполнение старой команды
выбрасывает InvalidOperationException; новая версия остаётся неподтверждённой.
Повторное подтверждение той же версии допустимо. RuleVersion — неизменяемый снимок;
обновление и подтверждение создают новый объект, не меняя ранее выданные снимки.
Перед запуском игры хост разрешает `Rules.Versioning.StartAdmission` как `IRuleStartAdmission` и вызывает `RequireConfirmed` с ожидаемой ревизией. Запуск должен использовать возвращённый снимок в том же последовательном игровом контексте. Неподтверждённая или устаревшая ревизия отклоняется.

CommandRegistrar проверяет весь пакет до регистрации: конкретный ICommand, ровно один
публичный конструктор с одним интерфейсным параметром и уникальный ключ.
Ключи Rules.Commands.ParseRules/ValidateRules/ConfirmRules разрешаются и исполняются
в тестах. Все три команды проверяются общим ArchitectureContractAssert; прямого
Resolve внутри доменных команд нет. RuleSetAdapter читает правила и SchemaVersion,
реализует только `IReadOnlyGameItem` и при отсутствующем ключе выбрасывает KeyNotFoundException.
Каталог и списки ошибок копируются и выдаются как read-only; массивы источников модулей
копируются при конструировании. Определения проверяются на корректность типа, ключа,
кодека и конечных согласованных Min/Max; нечисловые границы запрещены.

## 4. Проверки и воспроизведение
Из корня репозитория:
```powershell
dotnet build SpaceBattle.sln --configuration Release -warnaserror
dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage
```
07.12.2026: 161/161 тест, 0 падений и пропусков; Release — 0 предупреждений/ошибок.
SpaceBattle.Lib: 585/585 строк, 361/361 ветвей — 100% Line Rate / 100% Branch Rate.
Исключения покрытия не добавляются; coverage удаляется после чтения Cobertura XML.
Проверяются примитивные и пользовательский кодеки, дефектные определения, защитные
копии, неподходящий тип/значение, устаревшая команда и независимость игровых Scope.
Это модульные проверки, а не доказательство end-to-end интеграции всех игровых веток.

## 5. Архитектурные решения и альтернативы
Используется только канонический статический SpaceBattle.Lib.IoC из dev, без своего
контейнера, глобального Root или второго ThreadLocal. Общие файлы, проекты, CI и
базовые тесты не меняются: относительно dev остаются только добавленные файлы.
Регистрация — composition root; команды получают узкие интерфейсы. Адаптер отделяет
набор правил от IGameItem и не создаёт конкретных игровых сущностей.

Менеджер и контексты рассчитаны на последовательное исполнение внутри игрового Scope;
они не гарантируют потокобезопасность и атомарность макросов. ThreadLocal-контекст IoC
не переносится автоматически через await. Для параллельной обработки нужны внешняя
сериализация или отдельная синхронизация/actor, но это не добавлено в данный модуль.
Вместо внедрения IRuleValidator можно было бы принимать только проверенный объект
CheckedRules; выбран валидатор, чтобы закрыть и начальное состояние, и UpdateSchema.
Вместо кодеков возможна закрытая иерархия значений с visitor, но она усложняет добавление
типов; стратегии сохраняют существующую структуру. Вместо ленивого менеджера можно
регистрировать готовый экземпляр на игру; текущий вариант требует явной регистрации
в каждом дочернем Scope. Сетевое согласование потребовало бы отдельного протокола,
идентификаторов участников, таймаутов и правил повторной доставки; здесь их нет.
