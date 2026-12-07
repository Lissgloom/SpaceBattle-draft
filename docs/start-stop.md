# start-stop

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, `7) 26.10.md` §5.2–5.3 и `12) 04.12.md`, Decorator: длительное действие ставит тот же прокси повторно и останавливается заменой делегата.

## 2. Состав модуля

**Core**

- `Core/Lifecycle/CommandInjectableCommand.cs`
- `Core/Lifecycle/ICommandInjectable.cs`
- `Core/Lifecycle/ISendable.cs`
- `Core/Lifecycle/IStartable.cs`
- `Core/Lifecycle/IStoppable.cs`
- `Core/Lifecycle/RegisterDependencyCommandInjectableCommand.cs`
- `Core/Lifecycle/RegisterIoCDependencyActionsStartCommand.cs`
- `Core/Lifecycle/RegisterIoCDependencyActionsStopCommand.cs`
- `Core/Lifecycle/RegisterIoCDependencySendCommand.cs`
- `Core/Lifecycle/RepeaterCommand.cs`
- `Core/Lifecycle/SendCommand.cs`
- `Core/Lifecycle/StartCommand.cs`
- `Core/Lifecycle/StopCommand.cs`

**Tests**

- `Tests/Lifecycle/CommandInjectableCommandTests.cs`
- `Tests/Lifecycle/LifecycleArchitectureTests.cs`
- `Tests/Lifecycle/LifecycleBoundaryTests.cs`
- `Tests/Lifecycle/LifecycleRegistrationTests.cs`
- `Tests/Lifecycle/RegisterDependencyCommandInjectableCommandTests.cs`
- `Tests/Lifecycle/RegisterIoCDependencySendCommandTests.cs`
- `Tests/Lifecycle/RepeaterLifecycleTests.cs`
- `Tests/Lifecycle/SendCommandTests.cs`
- `Tests/Lifecycle/SendRegistrationCoverageTests.cs`
- `Tests/Lifecycle/StartCommandTests.cs`
- `Tests/Lifecycle/StopCommandTests.cs`

## 3. Поток выполнения, IoC и Scope

. `StartCommand` готовит `CommandInjectableCommand` и ставит его в очередь.
. `RepeaterCommand` выполняет действие и возвращает прокси в очередь; при сбое запуска поставленный прокси обезвреживается.
. `StopCommand` заменяет реализацию на `EmptyCommand`, не обходя FIFO; `SendCommand` передаёт команду приёмнику.

Ключи: `Actions.Start`, `Actions.Stop`, `Commands.CommandInjectable`, `Commands.Send`; зависимости: `Adapters.IStartable`, `Adapters.IStoppable`, `Adapters.ISendable`. Экземпляр прокси создаётся для действия, не разделяется глобально.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон: **113 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 364/364 · 164/164. Roslyn: 0 комментариев в 66 файлах.

Проверены замена и поломка прокси, отказ приёмника, конкурентные Execute/Inject, отмена до первого кванта и повторная постановка. Нулевой лимит `RepeaterCommand` ничего не выполняет и не ставит в очередь; отрицательный отклоняется. `StopCommand` при отсутствии активной команды ничего не делает: повторный вызов не инъецирует замену снова.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** узкие роли, прокси и декоратор реализуют `ICommand`, создание и доставка отделены от предметной работы (SOLID); IoC только в сборке. **Граница:** уже начатый делегат не прерывается; O(1) относится к подмене, не к немедленному освобождению всех мест в очереди.

- **Что хранится в FIFO?** Стабильная ссылка на прокси, не копии реализации.
- **Зачем EmptyCommand вместо удаления из очереди?** Не нужен поиск и изменение порядка других команд.
- **Можно ли остановить уже выполняемый делегат?** Не этой заменой; она влияет на последующие обращения.
