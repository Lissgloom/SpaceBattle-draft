# start-stop

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, `7) 26.10.md` §5.2–5.3, `10) 20.11.md` и `11) 20.11.md` (Proxy), `12) 04.12.md` (Decorator): длительное действие возвращает тот же прокси в очередь и останавливается его необратимой деактивацией.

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

1. `StartCommand` проверяет отсутствие активной операции и соответствие прокси. `Inject` отклоняет остановленный прокси до постановки в очередь. При отказе постановки или записи активной ссылки прокси необратимо деактивируется.
2. `RepeaterCommand` возвращает прокси в очередь после успешного шага, если лимит не исчерпан и прокси всё ещё указывает на этот декоратор.
3. `StopCommand` атомарно переводит прокси на закрытую пустую цель и очищает активную ссылку, не обходя FIFO. `SendCommand` передаёт исходную команду приёмнику.

Ключи: `Actions.Start`, `Actions.Stop`, `Commands.CommandInjectable`, `Commands.Send`; зависимости: `Adapters.IStartable`, `Adapters.IStoppable`, `Adapters.ISendable`. Каждый регистратор публикует один ключ атомарно и отклоняет дубликаты в своём Scope. Фабрика прокси не принимает аргументов; остальные принимают ровно одну ненулевую цель и проверяют её до вызова адаптера.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон: **146 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 513/513 · 266/266. Roslyn: 67 исходников, 0 комментариев, токены и директивы сохранены.

Проверены замена цели до остановки, отказ приёмника, конкурентные Execute/Inject, отмена до первого кванта и повторная постановка. `RestartRequiresFreshProxyWhileStoppedEntryRemainsInFifo` проверяет отказ повторного запуска прежнего прокси и запуск нового при безвредной старой записи в очереди. Повторные `Stop` и `Deactivate` идемпотентны.

## 5. «Отче наш», границы и шпаргалка

**Граница хоста:** игра сериализует Start, Stop и исполнение очереди. Атомарно состояние прокси, а не составной переход `ActiveCommand` плюс очередь. Уже начатая команда не прерывается; O(1) относится к деактивации, а не к физическому удалению из FIFO. Ссылка `ActiveCommand` очищается через Stop, а не автоматически по исчерпании лимита. После Stop для запуска нужен свежий прокси, даже если старая запись уже извлечена.

Повторитель резервирует попытку до запуска шага и отклоняет параллельный или повторный вход во время шага. Ошибка шага расходует попытку, сбрасывает признак исполнения и не ставит прокси в очередь. Остановка во время шага предотвращает повторную постановку; если остановка пересеклась с уже начатой передачей приёмнику, запись в FIFO безопасна: остановленный прокси пуст.

- **Что хранится в FIFO?** Стабильная ссылка на прокси, не копии реализации.
- **Зачем EmptyCommand вместо удаления из очереди?** Не нужен поиск и изменение порядка других команд.
- **Можно ли остановить уже выполняемый делегат?** Не этой заменой; она влияет на последующие обращения.
