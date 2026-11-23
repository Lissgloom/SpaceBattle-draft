# move: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `a5e4af1d60a8f7eec81fff780b8f7894b4d78bcc`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

Перемещение объекта: новая позиция равна старой позиции плюс скорость. Макросы движения и вращения собираются из конфигурации.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Movement/IMoving.cs` — `IMoving`.
- `Core/Movement/MoveCommand.cs` — `MoveCommand`.
- `Core/Movement/RegisterIoCDependencyMacroMoveRotateCommand.cs` — `RegisterIoCDependencyMacroMoveRotateCommand`.
- `Core/Movement/RegisterIoCDependencyMoveCommand.cs` — `RegisterIoCDependencyMoveCommand`.
- `Tests/Movement/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Movement/MoveCommandTests.cs` — `MoveCommandTests`.
- `Tests/Movement/RegisterIoCDependencyMacroMoveRotateCommandTests.cs` — `RegisterIoCDependencyMacroMoveRotateCommandTests`.
- `Tests/Movement/RegisterIoCDependencyMoveCommandTests.cs` — `RegisterIoCDependencyMoveCommandTests`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

RegisterIoCDependencyMoveCommand связывает Commands.Move с Adapters.IMoving. MoveCommand получает один IMoving и меняет Position. RegisterIoCDependencyMacroMoveRotateCommand регистрирует Macro.Move/Macro.Rotate; CreateMacroCommandStrategy читает Specs.Move/Specs.Rotate (string[]), создаёт команды и Commands.Macro. Сами спецификации, адаптер и Commands.Rotate поставляются снаружи.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

MoveCommandTests проверяет результат, null и ошибки getter/setter. Тесты регистраций проверяют создание, порядок макросов и отсутствующие зависимости.

### Навигация по тестам

- `Tests/Movement/ArchitectureContractTests.cs`: `MoveCommandHasOneInterfaceConstructorAndRejectsNull`, `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
- `Tests/Movement/MoveCommandTests.cs`: `Constructor_ShouldThrow_WhenMovingIsNull`, `Execute_ShouldChangePosition_WhenValidInput`, `Execute_ShouldThrowException_WhenPositionCannotBeRead`, `Execute_ShouldThrowException_WhenVelocityCannotBeRead`, `Execute_ShouldThrowException_WhenPositionCannotBeSet`.
- `Tests/Movement/RegisterIoCDependencyMacroMoveRotateCommandTests.cs`: `MacroMove_ResolvesAndExecutesConfiguredCommands`, `MacroRotate_ResolvesAndExecutesConfiguredCommands`, `MacroMove_ShouldThrow_WhenSpecNotRegistered`.
- `Tests/Movement/RegisterIoCDependencyMoveCommandTests.cs`: `Execute_RegistersCommandsMoveDependency`, `ResolvedStrategy_ShouldThrow_WhenArgsMissingOrNull`, `ResolvedStrategy_ShouldThrow_WhenAdapterNotRegistered`.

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
**71/71**, не выполнено: 0.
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

Нарушений основных инвариантов в добавленном игровом коде не обнаружено. Обе RegisterIoCDependency*Command — инфраструктура. Ошибки размерности Point/Vector прерывают движение. MacroCommand не транзакция. В auto-adapter повторены IMoving и MoveCommand по другим путям. Macro.Rotate не означает наличие rotate в этой независимой ветке.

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
