# game-builder

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, `8) 06.11.md` (инициализация Builder), `9) 09.11.md` (методы заменить командами): сборка игры как конфигурируемая последовательность узких стадий.

## 2. Состав модуля

**Core**

- `Core/Builder/CommandDrivenGameSessionBuilder.cs`
- `Core/Builder/CreateSessionScopeBuildCommand.cs`
- `Core/Builder/GameEntityBlueprint.cs`
- `Core/Builder/GameSessionBlueprint.cs`
- `Core/Builder/GameSessionContext.cs`
- `Core/Builder/GameSessionResult.cs`
- `Core/Builder/IGameSessionBuilder.cs`
- `Core/Builder/IGameSessionContext.cs`
- `Core/Builder/ISessionEntitiesBuildable.cs`
- `Core/Builder/ISessionScopeBuildable.cs`
- `Core/Builder/ISessionStorageBuildable.cs`
- `Core/Builder/InitializeSessionStorageBuildCommand.cs`
- `Core/Builder/PopulateSessionEntitiesBuildCommand.cs`
- `Core/Builder/RegisterIoCDependencyGameSessionBuilderCommand.cs`
- `Core/Builder/SessionEntitiesStageFactory.cs`
- `Core/Builder/SessionScopeStageFactory.cs`
- `Core/Builder/SessionStorageStageFactory.cs`
- `Core/Storage/ISessionEntityStore.cs`
- `Core/Storage/InMemorySessionEntityStore.cs`
- `Core/Storage/DelegateSessionEntityStore.cs`

**Tests**

- `Tests/Builder/BuilderBoundaryTests.cs`
- `Tests/Builder/CommandDrivenGameSessionBuilderTests.cs`
- `Tests/Builder/GameBuilderArchitectureTests.cs`
- `Tests/Builder/GameBuilderConstructorTests.cs`
- `Tests/Builder/GameBuilderRollbackTests.cs`
- `Tests/Builder/GameBuilderScopeTests.cs`
- `Tests/Builder/GameBuilderStoreTests.cs`

## 3. Поток выполнения, IoC и Scope

1. Builder получает контекст по blueprint и создаёт дочерний Scope.
2. Внутри него он разрешает список команд-стадий и запускает макрокоманду: инициализация хранилища и очереди, затем наполнение сущностями.
3. Стадии `ITransactionalOperation` используют общий журнал до создания `GameSessionResult`. Если стадия завершается ошибкой, компенсации откатывают записи в обратном порядке внутри дочернего Scope; Builder восстанавливает исходные ссылки контекста, а `InSeparateScopeCommand` — предыдущий активный Scope.

Регистратор публикует одним пакетом `Game.Session.Builder.Default`, `Game.Session.Context.Create`, `Game.Session.Scope.Create`, `Game.Session.Build.InitStorage`, `Game.Session.Build.PopulateEntities`, `GameBuilder.Commands.Macro`, `Game.Repository.Create` и `Game.Items.Create`. Хост предоставляет `Game.Session.CreateCommandQueue` (без аргументов) и `Game.Session.WrapReceiver` (с очередью). Стадия хранилища сначала создаёт репозиторий, очередь и receiver, затем одним пакетом публикует `Game.Session.Id`, `GameBuilder.Repository`, `GameBuilder.Entity.Get`, `Game.CommandsReceiver`, `Engine.Loop.Container`, `Engine.Loop.FrameLimit` и `Specs.*`, после чего сохраняет ссылки в контексте. Фабрики модуля проверяют число и тип аргументов до выполнения тела фабрики.

## 4. Тесты и проверенные сценарии


Проверены последовательность стадий, изоляция игр, отказ регистрации в замороженной конфигурации, создание игры через `RedirectingScope` и точная арность фабрик. Тест частично выполненной записи подтверждает удаление новой сущности, восстановление прежней записи, очистку ссылок контекста и восстановление родительского Scope. При ошибке компенсации тест проверяет идентичность первичного и вторичного исключений и выполнение оставшегося отката. Архитектурные тесты используют общий `ArchitectureContractAssert`.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** узкая роль на стадию; домен не знает реестр. Composition Root переопределяет `Game.Repository.Create` одной фабрикой `DelegateSessionEntityStore(save, remove, retrieve)`, без зависимости от ветки `storage`. `retrieve` сообщает об отсутствии через `KeyNotFoundException`, а `remove` должен допускать отсутствующий ID. **Граница:** обычная стадия без зарегистрированных компенсаций не откатывает произвольные внешние эффекты; отказ самого отката возвращается в `AggregateException`.

- **Зачем Builder и MacroCommand одновременно?** Builder выбирает и собирает этапы, макрокоманда только исполняет готовый порядок.
- **Где появляются игровые регистрации?** В новом дочернем Scope, не в общем родителе.
- **Можно добавить шаг, меняя общий контракт?** Нет необходимости: добавить фабрику команды и её ключ в план.

[F-P2-07] Buffer entity writes until all build stages succeed.

Release (-warnaserror): 0 errors, 0 warnings. 139 tests, 0 failures, 0 skipped. SpaceBattle.Lib: Line 544/544, Branch 214/214 (100% Line / 100% Branch). Roslyn: 71 files, 0 comments, tokens and directives preserved.
