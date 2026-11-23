# game-builder: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `b443e7f2681fceaecf8ade413da429e335377518`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

Сборка из blueprint отдельной игровой сессии: Scope, repository, очередь, свойства объектов и спецификации макросов; стадии расширяются добавлением ключей.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Builder/CommandDrivenGameSessionBuilder.cs` — `CommandDrivenGameSessionBuilder`.
- `Core/Builder/CreateSessionScopeBuildCommand.cs` — `CreateSessionScopeBuildCommand`.
- `Core/Builder/GameEntityBlueprint.cs` — `GameEntityBlueprint`.
- `Core/Builder/GameSessionBlueprint.cs` — `GameSessionBlueprint`.
- `Core/Builder/GameSessionContext.cs` — `GameSessionContext`.
- `Core/Builder/ICommandContainer.cs` — `ICommandContainer`.
- `Core/Builder/ICommandReceiver.cs` — `ICommandReceiver`.
- `Core/Builder/IGameSessionBuilder.cs` — `IGameSessionBuilder`.
- `Core/Builder/IGameSessionContext.cs` — `IGameSessionContext`.
- `Core/Builder/ISessionEntitiesBuildable.cs` — `ISessionEntitiesBuildable`.
- `Core/Builder/ISessionScopeBuildable.cs` — `ISessionScopeBuildable`.
- `Core/Builder/ISessionStorageBuildable.cs` — `ISessionStorageBuildable`.
- `Core/Builder/InitializeSessionStorageBuildCommand.cs` — `InitializeSessionStorageBuildCommand`.
- `Core/Builder/PopulateSessionEntitiesBuildCommand.cs` — `PopulateSessionEntitiesBuildCommand`.
- `Core/Builder/RegisterIoCDependencyGameSessionBuilderCommand.cs` — `RegisterIoCDependencyGameSessionBuilderCommand`.
- `Core/Builder/SessionBuildStepFactory.cs` — `SessionBuildStepFactory`.
- `Core/Storage/IGameRepository.cs` — `IGameRepository`.
- `Core/Storage/InMemoryGameRepository.cs` — `InMemoryGameRepository`.
- `Tests/Builder/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Builder/BuilderBoundaryTests.cs` — `BuilderBoundaryTests`.
- `Tests/Builder/CommandDrivenGameSessionBuilderTests.cs` — `CommandDrivenGameSessionBuilderTests`, `AssertInScopeCommand`.
- `Tests/Builder/ConstructorTests.cs` — `ConstructorTests`.
- `Tests/Builder/RepositoryCoverageTests.cs` — `RepositoryCoverageTests`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

RegisterIoCDependencyGameSessionBuilderCommand регистрирует Game.Session.Context.Create, Game.Repository.Create, Game.Items.Create, Game.Session.Scope.Create, Game.Session.Build.InitStorage/PopulateEntities, Game.Session.Builder.Default и Commands.Macro. CommandDrivenGameSessionBuilder.Build создаёт контекст и Scope, собирает стадии и исполняет макрос внутри InSeparateScopeCommand. SessionBuildStepFactory.InitializeStorage регистрирует Game.Session.Id, Engine.Loop.FrameLimit/Container, Game.Repository, Game.Entity.Get, Game.CommandsReceiver и MacroSpecs. Game.Session.CreateCommandQueue и Game.Session.WrapReceiver нужны извне.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

CommandDrivenGameSessionBuilderTests проверяет Scope, свойства, очередь, спецификации, повторяющиеся ID и null. BuilderBoundaryTests.MissingQueueRestoresScope проверяет finally при ошибке; EmptyIdAndInvalidFrameFail — ID/лимит. RepositoryCoverageTests — удаление и некорректные ID.

### Навигация по тестам

- `Tests/Builder/ArchitectureContractTests.cs`: `CreateSessionScopeBuildCommandHasOneInterfaceConstructorAndRejectsNull`, `InitializeSessionStorageBuildCommandHasOneInterfaceConstructorAndRejectsNull`, `PopulateSessionEntitiesBuildCommandHasOneInterfaceConstructorAndRejectsNull`, `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
- `Tests/Builder/BuilderBoundaryTests.cs`: `MissingQueueRestoresScope`, `EmptyIdAndInvalidFrameFail`.
- `Tests/Builder/CommandDrivenGameSessionBuilderTests.cs`: `Build_CreatesIsolatedScopeRepositoryAndPopulatesEntities`, `Build_ThrowsInvalidOperationException_WhenEntityIdsDuplicate`, `Build_ThrowsArgumentNullException_WhenBlueprintIsNull`, `Execute`.
- `Tests/Builder/ConstructorTests.cs`: `CreateSessionScopeBuildCommandRejectsNull`, `InitializeSessionStorageBuildCommandRejectsNull`, `PopulateSessionEntitiesBuildCommandRejectsNull`.
- `Tests/Builder/RepositoryCoverageTests.cs`: `RemoveDeletesOnlySelectedEntityAndMissingIdIsNoOp`, `RemoveRejectsInvalidIdWithoutChangingRepository`.

IoC-тесты владеют экземпляром IocFixture (контейнер и дочерний Scope на экземпляр теста,
Dispose восстанавливает Scope и освобождает контейнер). Остальные тесты используют
локальные объекты/Moq и не нуждаются в искусственном Scope. Статические helpers создают
локальные данные, общих изменяемых тестовых полей не обнаружено. Зависимостей исходников
Tests от .git/coverage-six, жёстких пользовательских путей и порядка запуска не найдено.

Выполнено из корня репозитория:

```shell
dotnet build SpaceBattle.sln -c Release -warnaserror
dotnet test Tests/SpaceBattle.Tests.csproj -c Release --no-build
```

Локально Windows, SDK 10.0.300: сборка без предупреждений/ошибок; тесты
**73/73**, не выполнено: 0.
TRX и логи находятся локально в .git/architecture-audit, в коммит не включены.
Coverage заново не измерялся. CI/PR и Linux-runner в этом аудите не проверялись.

## 5. Проверка по «Отче наш» и нюансы

### Проверенные инварианты

- **OCP:** git diff --name-status dev даёт только A вне этого документа; Core/Tests/CI
  базы не изменены, старых копий базовых типов по альтернативным путям внутри ветки нет.
  Повторы типов МЕЖДУ независимыми ветками перечислены ниже и требуют отдельной интеграции.
- **SRP/ISP/DIP:** нет конкретных игровых классов Ship/Asteroid/Bullet/Bag/Backpack;
  команды используют роли. Предметные строки в тестах — примеры данных, не классы.
  Конкретные инфраструктурные зависимости и спорные границы интерфейсов отмечены ниже.
- **Состояние:** нет Singleton, static ServiceLocator, пользовательских mutable static
  словарей/счётчиков. Чистые static-методы, const и неизменяемые примитивы допустимы.
  Архитектурный reflection-тест фильтрует compiler-generated types и не является
  полноценным доказательством: выполнен и ручной просмотр исходников.
- **Команды:** игровые команды имеют суффикс Command, реализуют void Execute(),
  принимают один интерфейс с проверкой null и не вызывают Resolve напрямую в Execute.
  Базовые ActionCommand/EmptyCommand/MacroCommand — инфраструктура композиции;
  регистраторы, фабрики, адаптеры, scope-обёртки и тестовые helpers — не игровые команды.
  Разрешённый Resolve в адаптере не делает игровую команду service locator.
- **Изоляция:** собственный контейнер/Scope либо локальные объекты; нет общих локальных
  файлов и глобального состояния. Пройденные тесты не доказывают транзакционность и
  конкурентную безопасность или отсутствие всех возможных межмодульных конфликтов.

### Конкретные замечания и условия стыковки

Три *BuildCommand — инфраструктурные стадии, формально один узкий интерфейс, но Action-свойства делегируют сборку SessionBuildStepFactory. Фабрика совмещает несколько стадий (спорное SRP), IGameSessionContext широкий, но игровой команде не передаётся. Build резолвит фабрики стадий в РОДИТЕЛЬСКОМ Scope до переключения: стадия должна откладывать child-зависимости до Execute. InitializeStorage может частично заполнить контекст, rollback нет. Blueprint/свойства копируются неглубоко: вложенные mutable objects могут разделяться сессиями. Регистратор перезаписывает Commands.Macro более узкой фабрикой, чем базовый регистратор: порядок регистраций влияет на контракт. IGameRepository/InMemoryGameRepository повторены из storage; ICommandContainer/ICommandReceiver — из lifecycle/loop. Это не изменение dev, но готовой общей сборки нет.

Замечания зафиксированы, но исходники намеренно не исправлялись: этот этап меняет только
документ. Независимые build/test не заменяют интеграционные тесты общего namespace,
IoC-ключей, времени жизни объектов и отказов между несколькими изменениями состояния.

### ????? ?????? ?????????????? ?????? ??????

?? ???? 13 ?????? ???? Tests/<??????>/ArchitectureContractTests.cs ?????????
???? ? ??? ?? SpaceBattle.Tests.ArchitectureContractTests. ? fuel/combat/game-builder
????? ??????????? SpaceBattle.Tests.ConstructorTests; ? storage/collisions/auth ?
CollisionTreeTests (? storage ???? Tests/Storage/CollisionTreeCoverageTests.cs).
?????? ????? ?? ??????? namespace. ??? ?????????? ????????? ?????? ????? ?????????
?????????? ????? ? ???????; ??????? ????????????? ????? ????? ?? ????????. ???????
(????? ????? ????? ????? ??????????, ?????????? ?????/namespace ?????? ???? ?????
?????????? ?????????? ? ????????? ?????????????? ???????) ??????????? ??? ???????
??????, ? ?? ??????? ???????????? ????? ? ???? ??????. ??????????? ?? ???? ?????
????? ????????????, ?? ?????????? ??????????? ?????? ???????????? ??? diff.
