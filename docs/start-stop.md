# start-stop: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `289a784fbc475c46043f5131a28cb9ebdd5e3aaf`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

Запуск и остановка длительного действия через заменяемую команду-обёртку; отправка команды получателю без знания очереди.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Lifecycle/CommandInjectableCommand.cs` — `CommandInjectableCommand`.
- `Core/Lifecycle/ICommandContainer.cs` — `ICommandContainer`.
- `Core/Lifecycle/ICommandInjectable.cs` — `ICommandInjectable`.
- `Core/Lifecycle/ICommandReceiver.cs` — `ICommandReceiver`.
- `Core/Lifecycle/ISendable.cs` — `ISendable`.
- `Core/Lifecycle/IStartable.cs` — `IStartable`.
- `Core/Lifecycle/IStoppable.cs` — `IStoppable`.
- `Core/Lifecycle/RegisterDependencyCommandInjectableCommand.cs` — `RegisterDependencyCommandInjectableCommand`.
- `Core/Lifecycle/RegisterIoCDependencyActionsStartCommand.cs` — `RegisterIoCDependencyActionsStartCommand`.
- `Core/Lifecycle/RegisterIoCDependencyActionsStopCommand.cs` — `RegisterIoCDependencyActionsStopCommand`.
- `Core/Lifecycle/RegisterIoCDependencySendCommand.cs` — `RegisterIoCDependencySendCommand`.
- `Core/Lifecycle/SendCommand.cs` — `SendCommand`.
- `Core/Lifecycle/StartCommand.cs` — `StartCommand`.
- `Core/Lifecycle/StopCommand.cs` — `StopCommand`.
- `Tests/Lifecycle/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Lifecycle/CommandInjectableCommandTests.cs` — `CommandInjectableCommandTests`.
- `Tests/Lifecycle/LifecycleRegistrationTests.cs` — `LifecycleRegistrationTests`.
- `Tests/Lifecycle/RegisterDependencyCommandInjectableCommandTests.cs` — `RegisterDependencyCommandInjectableCommandTests`.
- `Tests/Lifecycle/RegisterIoCDependencySendCommandTests.cs` — `RegisterIoCDependencyActionsStartCommandTests`.
- `Tests/Lifecycle/SendCommandTests.cs` — `SendCommandTests`.
- `Tests/Lifecycle/SendRegistrationCoverageTests.cs` — `SendRegistrationCoverageTests`.
- `Tests/Lifecycle/StartCommandTests.cs` — `StartCommandTests`.
- `Tests/Lifecycle/StopCommandTests.cs` — `StopCommandTests`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

RegisterDependencyCommandInjectableCommand добавляет Commands.CommandInjectable (новый экземпляр на каждый Resolve). RegisterIoCDependencyActionsStartCommand/StopCommand связывают Actions.Start/Stop с Adapters.IStartable/IStoppable. StartCommand инжектирует RepeatableCommand, сохраняет ActiveCommand и отправляет QueuedCommand Receiver. StopCommand подменяет вложенную команду ReplacementCommand и очищает ActiveCommand. RegisterIoCDependencySendCommand добавляет Commands.Send через Adapters.ISendable.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

CommandInjectableCommandTests проверяет отсутствие Inject и замену; StartCommandTests/StopCommandTests — передачу, очистку, null и остановку без запуска. LifecycleRegistrationTests.CancellationBeforeFirstTickDoesNotRunAction проверяет отмену до тика. SendRegistrationCoverageTests проверяет исходную цель и передачу команды.

### Навигация по тестам

- `Tests/Lifecycle/ArchitectureContractTests.cs`: `StartCommandHasOneInterfaceConstructorAndRejectsNull`, `StopCommandHasOneInterfaceConstructorAndRejectsNull`, `SendCommandHasOneInterfaceConstructorAndRejectsNull`, `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
- `Tests/Lifecycle/CommandInjectableCommandTests.cs`: `Inject_ShouldThrow_WhenCommandIsNull`, `Execute_ShouldRunInjectedCommand`, `Execute_ShouldRunReplacementCommand_AfterReInjection`, `Execute_ShouldThrowInvalidOperationException_WhenNoCommandInjected`.
- `Tests/Lifecycle/LifecycleRegistrationTests.cs`: `RegistrationsValidateArguments`, `CancellationBeforeFirstTickDoesNotRunAction`.
- `Tests/Lifecycle/RegisterDependencyCommandInjectableCommandTests.cs`: `Execute_RegistersResolvableCommandInjectableTypes`, `ResolvedStrategy_ReturnsDistinctInstanceEachTime`.
- `Tests/Lifecycle/RegisterIoCDependencySendCommandTests.cs`: `Execute_RegistersActionsStartDependency`, `ResolvedStrategy_ShouldThrow_WhenArgsMissingOrNull`, `ResolvedStrategy_ShouldThrow_WhenAdapterNotRegistered`.
- `Tests/Lifecycle/SendCommandTests.cs`: `Constructor_ShouldThrow_WhenSendableIsNull`, `Execute_PassesCommandToReceiver`, `Execute_ShouldThrow_WhenCommandOrReceiverIsNull`, `Execute_PropagatesException_WhenReceiverFails`.
- `Tests/Lifecycle/SendRegistrationCoverageTests.cs`: `RegistrationRejectsNullContainerAndInvalidTargets`, `ResolvedCommandSendsOriginalCommandToReceiver`.
- `Tests/Lifecycle/StartCommandTests.cs`: `Constructor_ShouldThrow_WhenStartableIsNull`, `Execute_InjectsRepeatableStoresReferenceAndEnqueuesWrapper`, `Execute_ShouldThrow_WhenAnyRequiredPropertyIsNull`.
- `Tests/Lifecycle/StopCommandTests.cs`: `Constructor_ShouldThrow_WhenStoppableIsNull`, `Execute_InjectsReplacementAndClearsActiveCommand`, `Execute_ThrowsInvalidOperationException_WhenCommandNotStarted`, `Execute_ThrowsArgumentNullException_WhenReplacementIsNull`.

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
**87/87**, не выполнено: 0.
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

CommandInjectableCommand — инфраструктурный изменяемый декоратор, поэтому конструктор без параметров здесь допустим, но не для новой игровой команды. IStartable — контекст одной операции, не интерфейс всех возможностей объекта. StartCommand.Execute меняет ActiveCommand ДО Receive: отказ получателя оставит частичный запуск. Связь Injectable и QueuedCommand должна обеспечиваться снаружи; автоматического повторного enqueue здесь нет. Inject/Execute не синхронизированы: один игровой поток. ICommandContainer повторяется в gameloop/game-builder, ICommandReceiver — в game-builder (разные пути, тот же namespace).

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
