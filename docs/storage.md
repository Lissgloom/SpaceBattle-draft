# storage: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `51f46458eb97ace6fafa3d06c26f74c3c3042ade`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

Экземплярное хранение IGameItem по строковым идентификаторам; отдельно есть таблица деревьев столкновений, а не инвентарь или транзакционный склад.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Collisions/CollisionTree.cs` — `CollisionTree`.
- `Core/Collisions/ICollisionStorageEntry.cs` — `ICollisionStorageEntry`.
- `Core/Storage/AddToStorageCommand.cs` — `AddToStorageCommand`.
- `Core/Storage/CreateGameEntityCommand.cs` — `CreateGameEntityCommand`.
- `Core/Storage/DeleteGameEntityCommand.cs` — `DeleteGameEntityCommand`.
- `Core/Storage/ICollisionTreeCreatable.cs` — `ICollisionTreeCreatable`.
- `Core/Storage/IGameEntityCreate.cs` — `IGameEntityCreate`.
- `Core/Storage/IGameEntityDelete.cs` — `IGameEntityDelete`.
- `Core/Storage/IGameRepository.cs` — `IGameRepository`.
- `Core/Storage/InMemoryGameRepository.cs` — `InMemoryGameRepository`.
- `Core/Storage/RegisterStorageDependenciesCommand.cs` — `RegisterStorageDependenciesCommand`.
- `Tests/Storage/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Storage/CollisionTreeCoverageTests.cs` — `CollisionTreeTests`.
- `Tests/Storage/CreateGameEntityCommandTests.cs` — `CreateGameEntityCommandTests`.
- `Tests/Storage/DeleteGameEntityCommandTests.cs` — `DeleteGameEntityCommandTests`.
- `Tests/Storage/InMemoryGameRepositoryTests.cs` — `InMemoryGameRepositoryTests`.
- `Tests/Storage/StorageRegistrationTests.cs` — `StorageRegistrationTests`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

RegisterStorageDependenciesCommand регистрирует Game.Repository через Game.Repository.Factory, Game.Entity.Get, Game.Entity.Add через Adapters.GameEntityCreate, Game.Entity.Remove через Adapters.GameEntityDelete. CreateGameEntityCommand генерирует Guid при пустом ID и вызывает Save; DeleteGameEntityCommand вызывает Remove. AddToStorageCommand записывает CollisionTree по двум порядкам пары форм.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

InMemoryGameRepositoryTests покрывает сохранение, удаление, отсутствие ID и аргументы. CreateGameEntityCommandTests — генерацию/сохранение ID и ошибку Save; DeleteGameEntityCommandTests — Remove и исключение. StorageRegistrationTests.StorageRegistersFactoriesAndUsesScopedRepository возвращает один заранее созданный repository. CollisionTreeTests проверяет уровни поиска и дубликаты.

### Навигация по тестам

- `Tests/Storage/ArchitectureContractTests.cs`: `CreateGameEntityCommandHasOneInterfaceConstructorAndRejectsNull`, `DeleteGameEntityCommandHasOneInterfaceConstructorAndRejectsNull`, `AddToStorageCommandHasOneInterfaceConstructorAndRejectsNull`, `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
- `Tests/Storage/CollisionTreeCoverageTests.cs`: `Constructor_ShouldThrow_WhenStatesIsNull`, `Constructor_WithRelativeStates_AddsAllStatesCorrectly`, `Add_ExistingStatePathWithDifferentFinalElement_AppendsSuccessfully`, `Contains_ReturnsFalse_ForEveryLevelOfMissingData`, `Add_DuplicateState_RemainsPresent`.
- `Tests/Storage/CreateGameEntityCommandTests.cs`: `Constructor_ShouldThrow_WhenContextIsNull`, `Execute_ShouldGenerateId_WhenIdIsMissing`, `Execute_ShouldNotOverwriteId_WhenIdAlreadyExists`, `Execute_ShouldPropagateException_WhenRepositoryThrows`.
- `Tests/Storage/DeleteGameEntityCommandTests.cs`: `Constructor_ShouldThrow_WhenContextIsNull`, `Execute_ShouldCallRemoveOnRepository`, `Execute_ShouldPropagateException_WhenRepositoryThrows`.
- `Tests/Storage/InMemoryGameRepositoryTests.cs`: `Save_ShouldStoreEntity_WhenValid`, `Save_ShouldThrowArgumentException_WhenIdIsEmptyOrWhitespace`, `Save_ShouldThrowArgumentNullException_WhenIdOrEntityIsNull`, `Retrieve_ShouldThrowKeyNotFoundException_WhenIdNotFound`, `Remove_ShouldRemoveEntity_WhenIdExists`.
- `Tests/Storage/StorageRegistrationTests.cs`: `StorageRegistersFactoriesAndUsesScopedRepository`, `CollisionStorageStoresBothKeys`.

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
**82/82**, не выполнено: 0.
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

Основные командные инварианты соблюдены. RegisterStorageDependenciesCommand — инфраструктура. Game.Repository.Factory обязана возвращать ОДИН экземпляр на игровой Scope: new repository на каждый вызов потеряет данные между Resolve. InMemoryGameRepository.Save перезаписывает ID, хранит ссылки, Dictionary не потокобезопасен. CreateGameEntityCommand сам выбирает ID (спорное SRP/недетерминизм); при отказе Save созданный ID уже записан. IGameRepository шире потребности каждой CRUD-команды (ISP). ICollisionStorageEntry/ICollisionTreeCreatable зависят от конкретного CollisionTree (DIP). Обратная пара форм получает то же дерево без инверсии относительных координат: симметрия данных должна быть доказана, тест проверяет только ссылки. Повторы типов storage/collisions/auth/game-builder требуют интеграционного решения.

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
