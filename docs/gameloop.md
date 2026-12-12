# gameloop

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, `6) 23.10.md`, `7) 26.10.md` §1–2 и `Диктофон 26.10.md` §1.3: очереди, кванты, установленный Scope и прокси на старом маршруте. Сохраняются отдельные стратегии ограничения прежнего игрового цикла.

## 2. Состав модуля

**Core**

- `Core/Loop/BoundedCommandQueue.cs`
- `Core/Loop/ForwardingGameProxy.cs` — прокси, узкий контракт `IForwardingRoute` и результат `ForwardingResult`.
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
- `docs/gameloop.md`

## 3. Поток выполнения, IoC и Scope

. `ServerThread` и `WorkerThreadLoop` обслуживают ограниченный FIFO; soft stop дренирует, hard stop отбрасывает ожидающие команды.
. `GameScheduler` отдаёт один игровой Scope одному воркеру за раз, ограничивая квант временем и количеством команд.
. Хост запускает первый квант `ForwardingGameProxy`. Прокси пересылает команды FIFO, пока назначение отвечает `Accepted`. При `Full` голова остаётся на месте, а назначение регистрирует одноразовый повтор. Освобождение места, остановка маршрута или остановка планировщика ставят повтор в очередь планировщика. При `Closed` прокси завершает задачу `Closed` неизменяемым списком непересланных команд в порядке FIFO и отклоняет новый вход.

Стратегии регистрируют `Engine.Loop.CanProceed`, `Engine.Loop.CanProceed.Init`, `Engine.Loop.CanProceed.Runtime`; читают `Engine.Loop.Container`, `Engine.Loop.FrameLimit`, `Engine.Loop.CurrentTick.Get`, `Engine.Loop.StartTick.Get`, `Engine.Loop.StartTick.Set`. Сам планировщик получает зависимости через конструктор и исполняет квант через `InSeparateScopeCommand`.

## 4. Тесты и проверенные сценарии


Ранние и устаревшие уведомления не запускают повторную передачу уже принятой команды. Исключение маршрута сохраняет очередь и разрешает явный повтор через `Execute`. Маршрут обязан бросать до приёма и уведомлять о реальном изменении готовности. Планировщик восстанавливает Scope также на границе каждой команды и её обработчика. Фабрики стратегий безаргументные; переходы legacy-стратегии меняют локальную регистрацию, поэтому требуют изменяемого игрового Scope (замороженный родитель допустим).

Проверены перекрёстная пересылка между двумя воркерами и автоматический повтор после освобождения места; отдельно — закрытие заполненной очереди остановкой игры или планировщика, сохранение двух непересланных команд в FIFO и закрытие после инфраструктурной ошибки.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** mailbox, планирование, команда и прокси разделены; зависимости проходят через узкие контракты. **Граница:** проверка заполнения и подписка на повтор защищены одним lock, а повтор выполняется вне него; воркер не ждёт освобождения места, но алгоритм не lock-free. Сигнал одноразовый и не резервирует слот: если его занял другой отправитель, прокси подпишется снова. Маршрутизация после закрытия остаётся за хостом.

- **Почему не возникает deadlock из конспекта?** Полные очереди отклоняют попытку, а воркеры не ждут друг друга при заполнении.
- **Прерывает ли Pause текущую команду?** Нет, действует на границе команд.
- **Сколько хранится в прокси?** Не больше заданной ёмкости, включая удерживаемую голову.

[F-P2-05] Forward outside the proxy gate; routes must not wait for capacity or callback completion.

Release (-warnaserror): 0 errors, 0 warnings. 138 tests, 0 failures, 0 skipped. SpaceBattle.Lib: Line 681/681, Branch 278/278 (100% Line / 100% Branch). Roslyn: 66 files, 0 comments, tokens and directives preserved.
