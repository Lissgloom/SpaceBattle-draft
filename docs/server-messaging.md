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

. WebSocket-обработчик декодирует JSON и вызывает координатор привязанного к сессии маршрута.
. Координатор проверяет поколение и дубли; роутер сверяет доверенные ID и allowlist, копирует payload, а воркер повторно проверяет поколение перед действием.
. Барьер сигнализирует по полноте или таймауту. При переносе `AgentMigrationBuffer` копирует сообщения до `2 × TTL`, затем закрывает старый вход; `CompleteMigration` воспроизводит FIFO через целевой координатор.

Ключи модуля: `Messaging.Serializer`, `Messaging.Handler`, `Messaging.Coordinator`, `Messaging.GenerationState.Create`, `Messaging.GenerationValidator`; wiring использует `Messaging.Router`, `Adapters.IWebSocketMessageContext`, `Scopes.Current`. Маршрут и состояние принадлежат сессии/игре; worker Scope предоставляет хост.

## 4. Тесты и проверенные сценарии

Локальный финальный Release-прогон: **115 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 419/419 · 212/212.

Проверены stale/duplicate и гонка Advance, подмена ID, граница карантина, replay и повтор после исключения. `ProxyBarrierScenarioTests` связывает два ожидаемых Proxy с реальным барьером, координаторами и `TrustedAgentActionRouter` (allowlist). Монотонные тестовые часы проверяют момент за один тик до дедлайна и ровно на дедлайне: молчание AgentB приводит к одному пробуждению, ход AgentA применяется, позднее решение AgentB отклоняется после Advance, оба свежих решения завершают следующий ход без таймаута.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** транспорт, маршрутизация, check и сигнал раздельны, обёртки подставляются через координатор, ключ клиента не выполняется как ключ IoC. `AgentMigrationBuffer` не запускает таймер hand-off: хост вызывает Complete и переключает маршруты. Нет рассылки состояния, надёжной доставки или встроенного ACL-wiring.

- **Где повторно проверяется поколение?** В очередной обёртке перед исполнением, не только на ingress.
- **Истёк TTL — новый маршрут переключается сам?** Нет; вход закрывается логически, replay и публикацию организует хост.
- **Дедупликация durable?** Нет, она локальна памяти координатора и поколению.
- **Блокирует ли молчащий агент игру навсегда?** Нет: дедлайн этого поколения даёт один сигнал, а протухший ответ не проходит проверку поколения.
