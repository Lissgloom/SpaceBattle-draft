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

**Tests**

- `Tests/Builder/BuilderBoundaryTests.cs`
- `Tests/Builder/CommandDrivenGameSessionBuilderTests.cs`
- `Tests/Builder/GameBuilderArchitectureTests.cs`
- `Tests/Builder/GameBuilderConstructorTests.cs`
- `Tests/Builder/GameBuilderScopeTests.cs`
- `Tests/Builder/GameBuilderStoreTests.cs`

## 3. Поток выполнения, IoC и Scope

. Builder получает контекст по blueprint и создаёт дочерний Scope.
. Внутри него он разрешает список команд-стадий и запускает макрокоманду: инициализация хранилища и очереди, затем наполнение сущностями.
. Возвращает `GameSessionResult`, прежний Scope восстанавливается даже при отказе.

Сборка: `Game.Session.Builder.Default`, `Game.Session.Context.Create`, `Game.Session.Scope.Create`, `Game.Session.Build.InitStorage`, `Game.Session.Build.PopulateEntities`, `GameBuilder.Commands.Macro`. Фабрики: `Game.Repository.Create`, `Game.Session.CreateCommandQueue`, `Game.Items.Create`, `Game.Session.WrapReceiver`. Стадии публикуют `Game.Session.Id`, `GameBuilder.Repository`, `GameBuilder.Entity.Get`, `Game.CommandsReceiver`, `Engine.Loop.Container`, `Engine.Loop.FrameLimit` и ключи blueprint.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон **до docs-прохода**: `c9dc932`, **97 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 351/351 · 142/142. Повторный запуск не выполнялся.

Проверены последовательность стадий, независимое состояние разных игр, свойства и макроспецификации, некорректные входы и восстановление Scope при отказе.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** узкая роль на стадию; мозаику из команд настраивает фабрика, домен не знает реестр (SOLID). **Граница:** `Core/Builder/SessionStorageStageFactory.cs:8–20` использует `ISessionEntityStore` и собственные ключи; готового моста к `storage` нет. Стадии не обеспечивают автоматический rollback внешних эффектов.

- **Зачем Builder и MacroCommand одновременно?** Builder выбирает и собирает этапы, макрокоманда только исполняет готовый порядок.
- **Где появляются игровые регистрации?** В новом дочернем Scope, не в общем родителе.
- **Можно добавить шаг, меняя общий контракт?** Нет необходимости: добавить фабрику команды и её ключ в план.
