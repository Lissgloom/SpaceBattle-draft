# collisions: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `1f418303de298eb9324cfb2b1ceccb75090a92de`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

Предрасчёт дискретных столкновений двумерных форм, дерево относительных состояний, файловый импорт/экспорт и проверка объекта относительно других.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Collisions/CheckCollisionsCommand.cs` — `CheckCollisionsCommand`.
- `Core/Collisions/CollisionTree.cs` — `CollisionTree`.
- `Core/Collisions/CreateCollisionInfoCommand.cs` — `CreateCollisionInfoCommand`.
- `Core/Collisions/CreateCollisionTreeCommand.cs` — `CreateCollisionTreeCommand`.
- `Core/Collisions/ICollisionCheckable.cs` — `ICollisionCheckable`.
- `Core/Collisions/ICollisionFileReadable.cs` — `ICollisionFileReadable`.
- `Core/Collisions/ICollisionFileWritable.cs` — `ICollisionFileWritable`.
- `Core/Collisions/ICollisionInfoCreatable.cs` — `ICollisionInfoCreatable`.
- `Core/Collisions/ICollisionObject.cs` — `ICollisionObject`.
- `Core/Collisions/ICollisionStorageEntry.cs` — `ICollisionStorageEntry`.
- `Core/Collisions/ICollisionTreeCreatable.cs` — `ICollisionTreeCreatable`.
- `Core/Collisions/ReadCollisionInfoFileCommand.cs` — `ReadCollisionInfoFileCommand`.
- `Core/Collisions/WriteCollisionInfoFileCommand.cs` — `WriteCollisionInfoFileCommand`.
- `Tests/Collisions/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Collisions/CheckCollisionsCommandTests.cs` — `CheckCollisionsCommandTests`.
- `Tests/Collisions/CollisionDataGenerationTests.cs` — `CollisionDataGenerationTests`.
- `Tests/Collisions/CollisionFileCommandsTests.cs` — `CollisionFileCommandsTests`.
- `Tests/Collisions/CollisionTreeTests.cs` — `CollisionTreeTests`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

CreateCollisionInfoCommand перебирает RelativeXs/Ys/Vxs/Vys и проверяет точки пути; CreateCollisionTreeCommand превращает RelativeStates в CollisionTree. WriteCollisionInfoFileCommand сохраняет четвёрки, ReadCollisionInfoFileCommand читает их. CheckCollisionsCommand ищет дерево по (target.Form, other.Form), вычисляет относительные позицию/скорость и записывает CollidedObjects/HasCollision. Собственных IoC-регистраций нет: контексты/адаптеры передаются снаружи. Регистрации Collision.* присутствуют в auth, не в этой ветке.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

CollisionDataGenerationTests покрывает неподвижное пересечение, отсутствие пересечения, путь со скоростью, размерность и создание дерева. CheckCollisionsCommandTests — наличие/отсутствие дерева, исключение себя, размерность. CollisionFileCommandsTests проверяет roundtrip и FormatException: Guid-файл в Path.GetTempPath(), удаление finally; никаких .git-путей.

### Навигация по тестам

- `Tests/Collisions/ArchitectureContractTests.cs`: `CheckCollisionsCommandHasOneInterfaceConstructorAndRejectsNull`, `CreateCollisionTreeCommandHasOneInterfaceConstructorAndRejectsNull`, `CreateCollisionInfoCommandHasOneInterfaceConstructorAndRejectsNull`, `ReadCollisionInfoFileCommandHasOneInterfaceConstructorAndRejectsNull`, `WriteCollisionInfoFileCommandHasOneInterfaceConstructorAndRejectsNull`, `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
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
**84/84**, не выполнено: 0.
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

Игровые команды имеют один интерфейс и не вызывают Resolve. Файловые команды — I/O-инфраструктура; CreateCollisionTreeCommand — подготовка индекса, но непосредственно new CollisionTree и concrete Tree в контрактах ограничивают DIP/OCP. Это не запрещённая конкретная игровая сущность, однако заменить индекс стратегией без изменения кода нельзя. Чтение строк с числом полей != 4 молча пропускается. HasCollisionOnPath использует Math.Abs(int.MinValue), который бросит OverflowException; очень большие скорости делают предрасчёт дорогим. Размерности >2 фактически проецируются на XY. Static-вспомогательные методы чистые, глобального состояния нет. При объединении auth/storage есть повторы CollisionTree и интерфейсов.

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
