# game-builder

## 1. Назначение
Сборка сессии стадиями-командами.

## 2. Добавленные файлы
- Core/Builder/CommandDrivenGameSessionBuilder.cs
- Core/Builder/CreateSessionScopeBuildCommand.cs
- Core/Builder/GameEntityBlueprint.cs
- Core/Builder/GameSessionBlueprint.cs
- Core/Builder/GameSessionContext.cs
- Core/Builder/IGameSessionBuilder.cs
- Core/Builder/IGameSessionContext.cs
- Core/Builder/ISessionEntitiesBuildable.cs
- Core/Builder/ISessionScopeBuildable.cs
- Core/Builder/ISessionStorageBuildable.cs
- Core/Builder/InitializeSessionStorageBuildCommand.cs
- Core/Builder/PopulateSessionEntitiesBuildCommand.cs
- Core/Builder/RegisterIoCDependencyGameSessionBuilderCommand.cs
- Core/Builder/SessionEntitiesStageFactory.cs
- Core/Builder/SessionScopeStageFactory.cs
- Core/Builder/SessionStorageStageFactory.cs
- Core/Storage/ISessionEntityStore.cs
- Core/Storage/InMemorySessionEntityStore.cs
- Tests/Builder/BuilderBoundaryTests.cs
- Tests/Builder/CommandDrivenGameSessionBuilderTests.cs
- Tests/Builder/GameBuilderArchitectureTests.cs
- Tests/Builder/GameBuilderConstructorTests.cs
- Tests/Builder/GameBuilderScopeTests.cs
- Tests/Builder/GameBuilderStoreTests.cs
- docs/game-builder.md

## 3. Публичные типы модуля
CommandDrivenGameSessionBuilder, CreateSessionScopeBuildCommand, GameEntityBlueprint, GameSessionBlueprint, GameSessionContext, IGameSessionBuilder, IGameSessionContext, ISessionEntitiesBuildable, ISessionScopeBuildable, ISessionStorageBuildable, InitializeSessionStorageBuildCommand, PopulateSessionEntitiesBuildCommand, RegisterIoCDependencyGameSessionBuilderCommand, SessionEntitiesStageFactory, SessionScopeStageFactory, SessionStorageStageFactory, ISessionEntityStore, InMemorySessionEntityStore.

## 4. Выполнение и решения аудита
Фабрики стадий резолвятся внутри дочернего Scope. SessionBuildStepFactory разделена на Scope/Storage/EntitiesStageFactory. GameBuilder.Commands.Macro не перезаписывает Commands.Macro. Общие queue/receiver из dev. Уникальные ISessionEntityStore/InMemorySessionEntityStore заменяют копии типов storage; для единого backend нужен адаптер composition root. GameBuilder.Repository/Entity.Get не конфликтуют с storage. Ошибка Build восстанавливает Scope, но не откатывает произвольные внешние эффекты стадий.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Engine.Loop.Container`
- `Engine.Loop.FrameLimit`
- `Game.CommandsReceiver`
- `Game.Items.Create`
- `Game.Repository.Create`
- `Game.Session.Build.InitStorage`
- `Game.Session.Build.PopulateEntities`
- `Game.Session.Builder.Default`
- `Game.Session.Context.Create`
- `Game.Session.CreateCommandQueue`
- `Game.Session.Id`
- `Game.Session.Scope.Create`
- `Game.Session.WrapReceiver`
- `GameBuilder.Commands.Macro`
- `GameBuilder.Entity.Get`
- `GameBuilder.Repository`
- `IoC.Register`
- `Scopes.New`

## 6. Проверки
07.12.2026: Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 95; 335/335; 138/138.
Blueprint валидируется и копирует коллекции при создании; значения свойств должны быть неизменяемыми или принадлежать сессии. Доступны только ключи `Specs.*`, ключи и шаги не дублируются. Стадии используют изменяемый контекст, а результат фиксирует ссылки на Scope, хранилище и очередь. Тест двух живых игр проверяет изоляцию очередей, сущностей и scoped-настроек.
Пропусков нет. Это фактические числители/знаменатели SpaceBattle.Lib, без исключения классов.
Coverage/TestResults удаляются сразу после чтения XML. CI/PR не запускались.
Точный набор сценариев находится в перечисленных тестах: нормальное выполнение,
невалидные входы, ошибки зависимостей и добавленные граничные/конкурентные случаи.

## 7. Отче наш и будущая стыковка
Игровые команды: один узкий интерфейс, null guard, void Execute, без прямого Resolve.
Регистрации/адаптеры/фабрики/scope-команды — отдельная инфраструктура.
Конкретных игровых сущностей нет. Общие контракты берутся из dev; тестовые классы
имеют уникальные имена, конфликтующий ArchitectureContractTests удалён.
Diff относительно dev строго Added. Общие файлы и CI не меняются в feature.
MacroCommand не откатывает изменения; падающие setter/внешние эффекты требуют отдельного
атомарного backend. Зелёная изолированная ветка не доказывает совместимость всех runtime-регистраций.
