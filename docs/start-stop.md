# start-stop

## 1. Назначение
Запуск и остановка длительных команд.

## 2. Добавленные файлы
- Core/Lifecycle/CommandInjectableCommand.cs
- Core/Lifecycle/ICommandInjectable.cs
- Core/Lifecycle/ISendable.cs
- Core/Lifecycle/IStartable.cs
- Core/Lifecycle/IStoppable.cs
- Core/Lifecycle/RegisterDependencyCommandInjectableCommand.cs
- Core/Lifecycle/RegisterIoCDependencyActionsStartCommand.cs
- Core/Lifecycle/RegisterIoCDependencyActionsStopCommand.cs
- Core/Lifecycle/RegisterIoCDependencySendCommand.cs
- Core/Lifecycle/SendCommand.cs
- Core/Lifecycle/StartCommand.cs
- Core/Lifecycle/StopCommand.cs
- Tests/Lifecycle/CommandInjectableCommandTests.cs
- Tests/Lifecycle/LifecycleArchitectureTests.cs
- Tests/Lifecycle/LifecycleBoundaryTests.cs
- Tests/Lifecycle/LifecycleRegistrationTests.cs
- Tests/Lifecycle/RegisterDependencyCommandInjectableCommandTests.cs
- Tests/Lifecycle/RegisterIoCDependencySendCommandTests.cs
- Tests/Lifecycle/SendCommandTests.cs
- Tests/Lifecycle/SendRegistrationCoverageTests.cs
- Tests/Lifecycle/StartCommandTests.cs
- Tests/Lifecycle/StopCommandTests.cs
- docs/start-stop.md

## 3. Публичные типы модуля
CommandInjectableCommand, ICommandInjectable, ISendable, IStartable, IStoppable, RegisterDependencyCommandInjectableCommand, RegisterIoCDependencyActionsStartCommand, RegisterIoCDependencyActionsStopCommand, RegisterIoCDependencySendCommand, SendCommand, StartCommand, StopCommand.

## 4. Выполнение и решения аудита
ICommandContainer/ICommandReceiver из dev. Start: Inject, Receive, затем ActiveCommand. При отказе Receive активное состояние не публикуется. CommandInjectableCommand использует Interlocked.Exchange и Volatile.Read. Start/Stop исполняются последовательно в игре; потокобезопасная ссылка не делает составную операцию транзакционной.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Actions.Start`
- `Actions.Stop`
- `Adapters.ISendable`
- `Adapters.IStartable`
- `Adapters.IStoppable`
- `Commands.CommandInjectable`
- `Commands.Send`
- `IoC.Register`

## 6. Проверки
07.12.2026: Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 106; 313/313; 142/142.
`StartCommand` проверяет активность и идентичность прокси очереди до мутации. Если enqueue или публикация ссылки падает, прокси обезвреживается. `RepeaterCommand` выполняет один шаг и возвращает тот же прокси в FIFO до исчерпания лимита. `StopCommand` подменяет реализацию на `EmptyCommand` без поиска по очереди. Жизненный цикл выполняется последовательно в одном акторе; receiver только ставит в очередь, а новый запуск использует свежий прокси и декоратор, чтобы старые записи не ожили. Исчерпание лимита прекращает постановку; ссылку на операцию освобождает Stop.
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
