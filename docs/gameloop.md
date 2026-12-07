# gameloop

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, `6) 23.10.md`, `7) 26.10.md` §1–2 и `Диктофон 26.10.md` §1.3: очереди, кванты, установленный Scope и прокси на старом маршруте. Сохраняются отдельные стратегии ограничения прежнего игрового цикла.

## 2. Состав модуля

**Core**

- `Core/Loop/BoundedCommandQueue.cs`
- `Core/Loop/ForwardingGameProxy.cs`
- `Core/Loop/GameLoopCommand.cs`
- `Core/Loop/GameScheduler.cs`
- `Core/Loop/HardStopCommand.cs`
- `Core/Loop/IGameLoop.cs`
- `Core/Loop/IWorkerMailbox.cs`
- `Core/Loop/IWorkerStart.cs`
- `Core/Loop/IWorkerStop.cs`
- `Core/Loop/RegisterLoopCanProceedInitializationCommand.cs`
- `Core/Loop/RegisterLoopCanProceedRuntimeCommand.cs`
- `Core/Loop/RegisterLoopCanProceedStandardCommand.cs`
- `Core/Loop/ServerThread.cs`
- `Core/Loop/SoftStopCommand.cs`
- `Core/Loop/StartServerThreadCommand.cs`
- `Core/Loop/WorkerThreadLoop.cs`

**Tests**

- `Tests/Loop/ForwardingGameProxyTests.cs`
- `Tests/Loop/GameLoopArchitectureTests.cs`
- `Tests/Loop/GameLoopBoundaryTests.cs`
- `Tests/Loop/GameLoopCommandTests.cs`
- `Tests/Loop/GameSchedulerTests.cs`
- `Tests/Loop/LoopStrategiesRegistrationTests.cs`
- `Tests/Loop/WorkerThreadTests.cs`

## 3. Поток выполнения, IoC и Scope

. `ServerThread` и `WorkerThreadLoop` обслуживают ограниченный FIFO; soft stop дренирует, hard stop отбрасывает ожидающие команды.
. `GameScheduler` отдаёт один игровой Scope одному воркеру за раз, ограничивая квант временем и количеством команд.
. `ForwardingGameProxy` за квант пробует переслать голову FIFO: если места нет, оставляет её для следующей попытки.

Стратегии регистрируют `Engine.Loop.CanProceed`, `Engine.Loop.CanProceed.Init`, `Engine.Loop.CanProceed.Runtime`; читают `Engine.Loop.Container`, `Engine.Loop.FrameLimit`, `Engine.Loop.CurrentTick.Get`, `Engine.Loop.StartTick.Get`, `Engine.Loop.StartTick.Set`. Сам планировщик получает зависимости через конструктор и исполняет квант через `InSeparateScopeCommand`.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон **до docs-прохода**: `1308aa8`, **105 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 494/494 · 196/196. Повторный запуск не выполнялся.

Проверены заполнение и закрытие, пауза/пробуждение, остановки, ошибки выполнения и обработчика, перекрёстная пересылка с полным назначением и повторная попытка.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** mailbox, планирование, команда и Proxy разделены; узкие `ICommand` / `ICommandReceiver`, нет глобального планировщика. **Граница:** `Core/Loop/GameScheduler.cs:167–175` использует короткую блокировку; нет ожидания ёмкости, но алгоритм не lock-free. В `Core/Loop/ForwardingGameProxy.cs:19–26` повторный квант не планируется самим прокси. Хост держит маршрут и выделяет кванты; закрытое назначение требует отдельной политики. Не заявлять автоматический балансировщик миграций.

- **Почему не возникает deadlock из конспекта?** Полные очереди отклоняют попытку, а воркеры не ждут друг друга при заполнении.
- **Прерывает ли Pause текущую команду?** Нет, действует на границе команд.
- **Сколько хранится в прокси?** Ёмкость его очереди плюс одна удерживаемая голова.
