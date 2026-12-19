# Модуль `gameloop`

## 1. Назначение

Модуль выполняет команды игры из ограниченной очереди в её `Scope`. Он поддерживает отдельный поток, распределение квантов между играми и пересылку ожидающих команд без ожидания места в очереди назначения (ЛР 3, ADR-006).

## 2. Компоненты и распределение обязанностей

| Компонент | Тип | Ответственность |
|---|---|---|
| `GameLoopCommand`, `IGameLoop` | Команда и роль | Получают следующую команду, выполняют её и передают ошибки обработчику. |
| `ServerThread`, `WorkerThreadLoop` | Исполнители | Запускают цикл в отдельном потоке и связывают его с очередью. |
| `BoundedCommandQueue` | Очередь | Хранит принятые команды в порядке FIFO и поддерживает режимы остановки. |
| `GameScheduler`, `ScheduledGame` | Планировщик и вход игры | Распределяют кванты между готовыми играми и не запускают два кванта одной игры одновременно. |
| `ForwardingGameProxy`, `IForwardingRoute` | Прокси и контракт маршрута | Передают голову FIFO либо сохраняют её до сигнала готовности. |
| `StartServerThreadCommand`, `SoftStopCommand`, `HardStopCommand` | Команды управления | Запускают поток или закрывают очередь с обработкой либо отбрасыванием хвоста. |

## 3. Ключи IoC и внешние зависимости

- `RegisterLoopCanProceedStandardCommand`, `RegisterLoopCanProceedInitializationCommand` и `RegisterLoopCanProceedRuntimeCommand` публикуют `Engine.Loop.CanProceed`, `Engine.Loop.CanProceed.Init` и `Engine.Loop.CanProceed.Runtime` соответственно.
- Для стратегий нужны `Engine.Loop.Container`, `Engine.Loop.CurrentTick.Get`, `Engine.Loop.StartTick.Get`, `Engine.Loop.StartTick.Set` и `Engine.Loop.FrameLimit`. Квантовая стратегия переключает `Engine.Loop.CanProceed` в текущем изменяемом `Scope`.

## 4. Гарантии и границы

1. Цикл зависит от роли `IGameLoop`, а обработчик ошибки задаётся отдельно. Планировщик выполняет команды и обработчики в `Scope` игры и восстанавливает контекст после каждого вызова.
2. SoftStop обрабатывает принятый хвост, HardStop его отбрасывает. `ScheduledGame.TryUnregister()` закрывает маршрут, отбрасывает хвост и освобождает `Scope` сразу либо по завершении захваченного кванта. Уже взятая команда не прерывается.
3. Прокси вызывает маршрут вне своей блокировки. При заполнении сохраняет голову FIFO, при закрытии возвращает список непереданных команд. Хост предоставляет маршрут без ожидания места и без исключений после приёма команды; сигнал готовности не резервирует ёмкость.
4. Внутренние блокировки (`lock`) удерживаются только для коротких операций со структурами очереди, планировщика и прокси. Команды, обработчики ошибок и вызовы маршрута пересылки выполняются вне блокировок. Регистраторы `Engine.Loop.CanProceed.*` сохранены для совместимости как legacy-стратегии тикового цикла и требуют изменяемого `Scope`. Для многоигрового расписания и переноса используются `GameScheduler` и `ForwardingGameProxy`.

5. Планировщик проверяет квант времени строго между командами. Долгий `Execute` удерживает рабочий поток до завершения, поэтому гарантии задержки зависят от ограничения времени выполнения самих команд. В [SliceYieldsToReadyGameAcrossIntBoundary](../Tests/Loop/GameSchedulerTests.cs) виртуальные часы `TimeProvider` продвигаются внутри команды. После её завершения квант получает другая готовая игра.

## 5. Проверка

Запустите `dotnet build SpaceBattle.sln --configuration Release -warnaserror`, затем `dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage` и `python .github/scripts/check-coverage.py ./coverage`.

## 6. Пример задания и проверки

Передайте три команды из одной игры в другую через `ForwardingGameProxy` на одном `GameScheduler`. Приостановите назначение с очередью на одно место. После `Full` закройте его через `SoftStop` и верните хвост из `Closed` в очередь источника.

`HostRequeuesOnlyUndeliveredTailAfterFullDestinationCloses` проверяет, что первая команда исполняется в `Scope` назначения, а остальные две в исходном `Scope` в порядке FIFO без повторов. См. [тесты модуля](../Tests/Loop/ForwardingGameProxyTests.cs).
