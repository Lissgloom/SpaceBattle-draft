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

. Builder получает контекст по blueprint и создаёт дочерний Scope.
. Внутри него он разрешает список команд-стадий и запускает макрокоманду: инициализация хранилища и очереди, затем наполнение сущностями.
. Стадии `ITransactionalOperation` используют общий журнал до создания `GameSessionResult`. Если стадия завершается ошибкой, компенсации откатывают записи в обратном порядке внутри дочернего Scope; Builder восстанавливает исходные ссылки контекста, а `InSeparateScopeCommand` — предыдущий активный Scope.

Сборка: `Game.Session.Builder.Default`, `Game.Session.Context.Create`, `Game.Session.Scope.Create`, `Game.Session.Build.InitStorage`, `Game.Session.Build.PopulateEntities`, `GameBuilder.Commands.Macro`. Фабрики: `Game.Repository.Create`, `Game.Session.CreateCommandQueue`, `Game.Items.Create`, `Game.Session.WrapReceiver`. Стадии публикуют `Game.Session.Id`, `GameBuilder.Repository`, `GameBuilder.Entity.Get`, `Game.CommandsReceiver`, `Engine.Loop.Container`, `Engine.Loop.FrameLimit` и ключи blueprint.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон: **106 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 443/443 · 170/170. Roslyn: 0 комментариев в 69 `.cs`-файлах.

Проверены последовательность стадий, изоляция игр и подключение внешнего хранилища. Тест частично выполненной записи подтверждает удаление новой сущности, восстановление прежней записи, очистку ссылок контекста и восстановление родительского Scope.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** узкая роль на стадию; домен не знает реестр. Composition Root переопределяет `Game.Repository.Create` одной фабрикой `DelegateSessionEntityStore(save, remove, retrieve)`, без зависимости от ветки `storage`. `retrieve` сообщает об отсутствии через `KeyNotFoundException`, а `remove` должен допускать отсутствующий ID. **Граница:** обычная стадия без зарегистрированных компенсаций не откатывает произвольные внешние эффекты; отказ самого отката возвращается в `AggregateException`.

- **Зачем Builder и MacroCommand одновременно?** Builder выбирает и собирает этапы, макрокоманда только исполняет готовый порядок.
- **Где появляются игровые регистрации?** В новом дочернем Scope, не в общем родителе.
- **Можно добавить шаг, меняя общий контракт?** Нет необходимости: добавить фабрику команды и её ключ в план.
