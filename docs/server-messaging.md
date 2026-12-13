# server-messaging

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, `7) 26.10.md` §1 и §4, `Диктофон 23.11.md` §1 и §4: сетевой вход, агентские решения с поколением, ожидание ответов и карантин сообщений при переносе.

## 2. Состав модуля

**Core**

- `Core/Messaging/AgentActionMessage.cs`
- `Core/Messaging/AgentMigrationBuffer.cs`
- `Core/Messaging/AgentResponseBarrier.cs`
- `Core/Messaging/AgentTurnCoordinator.cs`
- `Core/Messaging/BarrierTurnCoordinator.cs`
- `Core/Messaging/GameGenerationState.cs`
- `Core/Messaging/GameStateSnapshot.cs`
- `Core/Messaging/IAgentActionRouter.cs`
- `Core/Messaging/IAgentTurnCoordinator.cs`
- `Core/Messaging/IGenerationValidator.cs`
- `Core/Messaging/IMessageSerializer.cs`
- `Core/Messaging/IWebSocketMessageContext.cs`
- `Core/Messaging/JsonMessageSerializer.cs`
- `Core/Messaging/MessageHandlingResult.cs` — коды результата, диагностический координатор и интерфейс наблюдателя.
- `Core/Messaging/MigrationHandoffCoordinator.cs` — возобновляемое завершение переноса и публикация нового маршрута.
- `Core/Messaging/RegisterMessagingDependenciesCommand.cs`
- `Core/Messaging/TrustedAgentActionRouter.cs`
- `Core/Messaging/WebSocketMessageHandler.cs`

**Tests**

- `Tests/Messaging/AgentTurnLifecycleTests.cs`
- `Tests/Messaging/GenerationRoutingTests.cs`
- `Tests/Messaging/MessagingArchitectureTests.cs`
- `Tests/Messaging/MessagingConcurrencyTests.cs`
- `Tests/Messaging/MessagingTests.cs`
- `Tests/Messaging/MigrationQuarantineTests.cs`
- `Tests/Messaging/ProxyBarrierScenarioTests.cs`
- `Tests/Messaging/WebSocketBoundaryTests.cs`

## 3. Поток выполнения, IoC и Scope

. WebSocket-обработчик декодирует JSON, вызывает координатор сессии и передаёт результат опциональному `IMessageHandlingObserver`. Коды различают `Accepted`, `RejectedStaleGeneration`, `RejectedDuplicate`, `RejectedBufferFull`, `RejectedQuarantineClosed`, `RejectedInvalidPayload`, `RejectedUnauthorized`; для старого `bool`-координатора используется `RejectedByCoordinator`. Невалидный payload и отказ авторизации по-прежнему завершают соединение.
. Координатор проверяет поколение и дубли; роутер сверяет доверенные ID и allowlist, копирует payload, а воркер повторно проверяет поколение перед действием.
. Барьер сигнализирует по полноте или таймауту. `MigrationHandoffCoordinator` открывает карантин на `2 × TTL` по `TimeProvider`. При вызове `CompleteMigration` на дедлайне или позднее он закрывает буфер, воспроизводит FIFO и под тем же lock публикует новый активный маршрут только после обработки всего буфера.

Одним пакетом публикуются `Messaging.Serializer`, `Messaging.Handler`, `Messaging.Coordinator`, `Messaging.GenerationState.Create`. Хост предоставляет `Messaging.GenerationValidator`, `Messaging.Router`, `Adapters.IWebSocketMessageContext` и worker Scope. У `Messaging.Handler` один ненулевой аргумент для адаптера, у остальных фабрик аргументов нет. Маршрут и состояние принадлежат сессии или игре.

## 4. Тесты и проверенные сценарии


Проверены stale/duplicate и гонка Advance, подмена ID, граница карантина, replay и повтор после исключения. `ProxyBarrierScenarioTests` связывает два ожидаемых Proxy с реальным барьером, координаторами и `TrustedAgentActionRouter` (allowlist). Монотонные тестовые часы проверяют момент за один тик до дедлайна и ровно на дедлайне: молчание AgentB приводит к одному пробуждению, ход AgentA применяется, позднее решение AgentB отклоняется после Advance, оба свежих решения завершают следующий ход без таймаута.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** транспорт, диагностика, маршрутизация и барьер раздельны; ключ клиента не выполняется как ключ IoC. Хост вызывает `CompleteMigration`, сам координатор переключает маршрут. Stale и duplicate при replay не блокируют очередь: это окончательные отказы. Исключение, полный или закрытый целевой буфер оставляют неуспешную голову и хвост для повтора. Уже обработанный префикс не повторяется; целевой `Accept` не должен публиковать действие, а затем бросать исключение. Replay выполняется синхронно и не обеспечивает durable-доставку.

- **Где повторно проверяется поколение?** В очередной обёртке перед исполнением, не только на ingress.
- **Истекло окно `2 × TTL` — новый маршрут уже активен?** Нет: старый вход отклоняет входящие сообщения, а новый становится активным только после успешного `CompleteMigration`.
- **Дедупликация durable?** Нет, она локальна памяти координатора и поколению.
- **Блокирует ли молчащий агент игру навсегда?** Нет: дедлайн этого поколения даёт один сигнал, а протухший ответ не проходит проверку поколения.

[F-P2-08] Serialize generation transitions and commands per GameId.

`BarrierTurnCoordinator` резервирует слот до маршрутизации. Дедлайн запрещает новые допуски, даже если поколение ещё актуально. Пробуждение происходит один раз по дедлайну, не дожидаясь уже начатой доставки. Позднее завершение освобождает попытку, но не меняет итог барьера; действие проверяет поколение перед применением. Отказ или исключение освобождает слот для повтора, пока приём открыт. Исходящая рассылка и подключение барьера к циклу хоста остаются задачами интеграции.

Release (-warnaserror): 0 errors, 0 warnings. 172 tests, 0 failures, 0 skipped. SpaceBattle.Lib: Line 700/700, Branch 348/348 (100% Line / 100% Branch). Roslyn: 69 files, 0 comments, tokens and directives preserved.

`GameGenerationState.Complete` закрывает запись под той же блокировкой, что и `RunIfCurrent` и `Advance`. Удаление освобождает запись после выхода из активного действия. Хост не должен повторно использовать идентификатор завершённой игры для старого потока сообщений.
