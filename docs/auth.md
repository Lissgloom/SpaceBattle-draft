# auth: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `0c95863784a5331f0c6417334749fa042867a8e8`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

Разрешения subject → object → action: проверить, добавить и удалить. Ветка также включает collision-модуль и его регистрации для самостоятельной компиляции; это не чистый модуль одних прав.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Authorization/AddPermissionCommand.cs` — `AddPermissionCommand`.
- `Core/Authorization/AuthTreeRepository.cs` — `AuthTreeRepository`.
- `Core/Authorization/CheckPermissionCommand.cs` — `CheckPermissionCommand`.
- `Core/Authorization/IAuthRepository.cs` — `IAuthRepository`.
- `Core/Authorization/IAuthorizable.cs` — `IAuthorizable`.
- `Core/Authorization/ICollisionInfoCreatable.cs` — `ICollisionInfoCreatable`.
- `Core/Authorization/ICollisionTreeCreatable.cs` — `ICollisionTreeCreatable`.
- `Core/Authorization/RegisterAuthDependenciesCommand.cs` — `RegisterAuthDependenciesCommand`.
- `Core/Authorization/RegisterIoCTreeDependenciesCommand.cs` — `RegisterIoCTreeDependenciesCommand`.
- `Core/Authorization/RemovePermissionCommand.cs` — `RemovePermissionCommand`.
- `Core/Collisions/AddToStorageCommand.cs` — `AddToStorageCommand`.
- `Core/Collisions/CheckCollisionsCommand.cs` — `CheckCollisionsCommand`.
- `Core/Collisions/CollisionTree.cs` — `CollisionTree`.
- `Core/Collisions/CreateCollisionInfoCommand.cs` — `CreateCollisionInfoCommand`.
- `Core/Collisions/CreateCollisionTreeCommand.cs` — `CreateCollisionTreeCommand`.
- `Core/Collisions/ICollisionCheckable.cs` — `ICollisionCheckable`.
- `Core/Collisions/ICollisionFileReadable.cs` — `ICollisionFileReadable`.
- `Core/Collisions/ICollisionFileWritable.cs` — `ICollisionFileWritable`.
- `Core/Collisions/ICollisionObject.cs` — `ICollisionObject`.
- `Core/Collisions/ICollisionStorageEntry.cs` — `ICollisionStorageEntry`.
- `Core/Collisions/ReadCollisionInfoFileCommand.cs` — `ReadCollisionInfoFileCommand`.
- `Core/Collisions/WriteCollisionInfoFileCommand.cs` — `WriteCollisionInfoFileCommand`.
- `Tests/Authorization/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Authorization/AuthCommandsTests.cs` — `AuthCommandsTests`.
- `Tests/Authorization/AuthTreeRepositoryTests.cs` — `AuthTreeRepositoryTests`.
- `Tests/Authorization/CoverageBoundaryTests.cs` — `CoverageBoundaryTests`.
- `Tests/Authorization/RegisterAuthDependenciesCommandTests.cs` — `RegisterAuthDependenciesCommandTests`.
- `Tests/Authorization/RegisterIoCTreeDependenciesCommandTests.cs` — `RegisterIoCTreeDependenciesCommandTests`.
- `Tests/Collisions/CheckCollisionsCommandTests.cs` — `CheckCollisionsCommandTests`.
- `Tests/Collisions/CollisionDataGenerationTests.cs` — `CollisionDataGenerationTests`.
- `Tests/Collisions/CollisionFileCommandsTests.cs` — `CollisionFileCommandsTests`.
- `Tests/Collisions/CollisionTreeTests.cs` — `CollisionTreeTests`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

RegisterAuthDependenciesCommand(repository, ioc) регистрирует Authorization.Repository и Authorization.Check/Add/Remove через Adapters.IAuthorizable. CheckPermissionCommand бросает UnauthorizedAccessException при отказе; Add/Remove вызывают IAuthRepository. AuthTreeRepository хранит вложенные экземплярные словари и удаляет пустые ветви. RegisterIoCTreeDependenciesCommand(storage, ioc) добавляет Collision.Storage; CollisionTree.Create/ReadFile, CollisionInfo.Create/WriteFile, Collision.Tree.Add, Commands.CheckCollisions через соответствующие Adapters.I*; Specs.MoveWithCollisionCheck = Commands.Move → Commands.CheckCollisions и Macro.MoveWithCollisionCheck. Commands.Move/Commands.Macro и адаптеры нужны извне.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

AuthCommandsTests — разрешено/отказано, делегирование и исключения; AuthTreeRepositoryTests/CoverageBoundaryTests — уровни прав, очистка, отсутствие разрешений. Тесты регистраций проверяют ключи и ошибки зависимостей. CollisionFileCommandsTests.ReadCollisionInfoFile_InvalidNumbers_ThrowsFormatException и WriteAndRead_CollisionFile_SyncsCorrectly создают уникальный Guid-каталог в Path.GetTempPath внутри try и удаляют в finally. Остальные collision-тесты проверяют путь/размерность/дерево.

### Навигация по тестам

- `Tests/Authorization/ArchitectureContractTests.cs`: `AddPermissionCommandHasOneInterfaceConstructorAndRejectsNull`, `CheckPermissionCommandHasOneInterfaceConstructorAndRejectsNull`, `RemovePermissionCommandHasOneInterfaceConstructorAndRejectsNull`, `CheckCollisionsCommandHasOneInterfaceConstructorAndRejectsNull`, `CreateCollisionTreeCommandHasOneInterfaceConstructorAndRejectsNull`, `CreateCollisionInfoCommandHasOneInterfaceConstructorAndRejectsNull`, `ReadCollisionInfoFileCommandHasOneInterfaceConstructorAndRejectsNull`, `WriteCollisionInfoFileCommandHasOneInterfaceConstructorAndRejectsNull`, `AddToStorageCommandHasOneInterfaceConstructorAndRejectsNull`, `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
- `Tests/Authorization/AuthCommandsTests.cs`: `Constructors_ShouldThrow_WhenContextIsNull`, `CheckPermission_PassesWhenAllowed_ThrowsWhenDenied`, `AddPermission_InvokesRepository`, `RemovePermission_InvokesRepositoryAndPropagatesKeyNotFound`.
- `Tests/Authorization/AuthTreeRepositoryTests.cs`: `Constructor_ShouldThrow_WhenTreeIsNull`, `Repository_ShouldAddCheckRemoveAndCleanEmptyBranches`, `RemovePermission_NonExistent_ThrowsKeyNotFoundException`, `Methods_ShouldThrowArgumentException_WhenAnyKeyIsEmptyOrWhitespace`.
- `Tests/Authorization/CoverageBoundaryTests.cs`: `StorageEntryRegistersBothDirectionsAndReplacesExistingTree`, `MissingPermissionAtEachLevelDoesNotChangeExistingRights`.
- `Tests/Authorization/RegisterAuthDependenciesCommandTests.cs`: `Constructor_ShouldThrow_WhenRepositoryIsNull`, `Execute_RegistersRepositoryAndAuthCommands`, `ResolvedStrategy_ShouldThrow_WhenArgsMissingOrAdapterUnregistered`.
- `Tests/Authorization/RegisterIoCTreeDependenciesCommandTests.cs`: `Constructor_ShouldThrow_WhenStorageIsNull`, `Execute_RegistersAllCollisionDependenciesAndMacro`, `ResolvedStrategies_ShouldThrow_WhenArgsMissingOrAdapterNotRegistered`.
- `Tests/Collisions/CheckCollisionsCommandTests.cs`: `Constructor_ShouldThrow_WhenContextIsNull`, `Execute_DirectTreeHit_SetsHasCollisionTrue`, `Execute_NoTreeExists_SetsHasCollisionFalse`, `Execute_FiltersOutTargetItself_AndReturnsCollided`, `Execute_InvalidDimension_ThrowsArgumentException`.
- `Tests/Collisions/CollisionDataGenerationTests.cs`: `Constructors_ShouldThrow_WhenContextIsNull`, `CreateCollisionInfo_ObjectsOverlapAtZeroVelocity_IncludesState`, `CreateCollisionInfo_NoCollision_ReturnsEmptyList`, `CreateCollisionInfo_WithVelocityCollisionOnPath_ReturnsState`, `CreateCollisionInfo_WithVelocityNoCollisionOnPath_ReturnsEmpty`, `CreateCollisionInfo_InvalidPointDimension_ThrowsArgumentException`, `CreateCollisionTreeCommand_ExecutesSuccessfully`.
- `Tests/Collisions/CollisionFileCommandsTests.cs`: `Constructors_ShouldThrow_WhenContextIsNull`, `WriteAndRead_CollisionFile_SyncsCorrectly`, `ReadCollisionInfoFile_InvalidNumbers_ThrowsFormatException`.
- `Tests/Collisions/CollisionTreeTests.cs`: `Constructor_ShouldThrow_WhenStatesIsNull`, `Constructor_WithRelativeStates_AddsAllStatesCorrectly`, `Add_ExistingStatePathWithDifferentFinalElement_AppendsSuccessfully`, `Contains_ReturnsFalse_ForEveryLevelOfMissingData`, `Add_DuplicateState_RemainsPresent`.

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
**106/106**, не выполнено: 0.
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

Игровые команды соблюдают один интерфейс/Execute/отсутствие прямого Resolve. Оба регистратора — инфраструктура, два параметра допустимы. Спорное ISP: IAuthorizable отдаёт полный IAuthRepository даже CheckPermissionCommand; авторизация сама по себе не доказывает личность клиента. AuthTreeRepository(tree) сохраняет внешний mutable tree без копии; нет межпоточной защиты. SRP ветки: collision-контракты ICollisionInfoCreatable/ICollisionTreeCreatable лежат в Core/Authorization, реализация — Core/Collisions; типы повторяются в collisions/storage. AddToStorageCommand находится в Core/Collisions, а в storage — Core/Storage: слепое объединение даёт повторный тип. Макрос MoveWithCollisionCheck проверяет столкновения ПОСЛЕ движения и не откатывает его, HasCollision не означает автоматический запрет. Наследуются concrete CollisionTree, симметрия относительных состояний и границы int из collision-модуля. Исправленные temp-пути проверены локально; состояние GitHub Actions не проверялось.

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
