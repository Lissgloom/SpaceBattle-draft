# server-messaging

## 1. Назначение
JSON/WebSocket и координация ответов поколения.

## 2. Добавленные файлы
- Core/Messaging/AgentActionMessage.cs
- Core/Messaging/AgentTurnCoordinator.cs
- Core/Messaging/GameGenerationState.cs
- Core/Messaging/GameStateSnapshot.cs
- Core/Messaging/IAgentActionRouter.cs
- Core/Messaging/IAgentTurnCoordinator.cs
- Core/Messaging/IGenerationValidator.cs
- Core/Messaging/IMessageSerializer.cs
- Core/Messaging/IWebSocketMessageContext.cs
- Core/Messaging/JsonMessageSerializer.cs
- Core/Messaging/RegisterMessagingDependenciesCommand.cs
- Core/Messaging/TrustedAgentActionRouter.cs
- Core/Messaging/WebSocketMessageHandler.cs
- Tests/Messaging/MessagingArchitectureTests.cs
- Tests/Messaging/GenerationRoutingTests.cs
- Tests/Messaging/MessagingConcurrencyTests.cs
- Tests/Messaging/MessagingTests.cs
- Tests/Messaging/WebSocketBoundaryTests.cs
- docs/server-messaging.md

## 3. Публичные типы модуля
AgentActionMessage, AgentTurnCoordinator, GameGenerationState, GameStateSnapshot, IAgentActionRouter, IAgentTurnCoordinator, IGenerationValidator, IMessageSerializer, IWebSocketMessageContext, JsonMessageSerializer, RegisterMessagingDependenciesCommand, WebSocketMessageHandler.

## 4. Выполнение и решения аудита
Хост создаёт `TrustedAgentActionRouter` с доверенными ID игры и агента из аутентифицированной сессии и явным списком фабрик команд, затем передаёт его как `Messaging.Router`. Ключ клиента не разрешается напрямую через IoC. Координатор и очередь применения должны использовать один `IGenerationValidator`. Проверка поколения, дедупликация в координаторе и enqueue сериализованы с `Advance`; воркер повторно проверяет поколение перед выполнением. `Receive` должен быть коротким, неблокирующим и не выполнять команду сам. Дедупликация — в памяти, не durable exactly-once.

Хост может установить для конкретной игры и поколения цепочку `IWebSocketMessageContext.Coordinator` → `AgentMigrationBuffer` → `BarrierTurnCoordinator` → `AgentTurnCoordinator`. Барьер учитывает только ожидаемых агентов и только после принятия сообщения нижележащим координатором. Он один раз выполняет команду пробуждения по полноте или таймауту; `Completion` различает эти исходы и сообщает сбой команды. Команда пробуждения должна быть потокобезопасной и не полагаться на текущий `Scope`.

`BeginMigration` переключает приём на ограниченный FIFO со своими копиями JSON. При заполнении `Accept` возвращает `false`; текущий WebSocket-обработчик не отправляет отдельный ответ об отказе. После установки поколения на стороне назначения хост вызывает `CompleteMigration`: назначение заново проверяет поколение и дедупликацию. Если оно выбрасывает исключение, неотправленный остаток остаётся для повтора с тем же назначением, а уже обработанный префикс не повторяется. Приём и переигрывание сериализованы; назначение не должно ждать операций этого буфера.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Adapters.IWebSocketMessageContext`
- `IoC.Register`
- `Messaging.Coordinator`
- `Messaging.GenerationState.Create`
- `Messaging.GenerationValidator`
- `Messaging.Handler`
- `Messaging.Router`
- `Messaging.Serializer`
- `Scopes.Current`

## 6. Проверки
07.12.2026: Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 114; 419/419; 212/212.
После остановки и снимка хост вызывает `BeginMigration(ttl, clock)` на старом маршруте. В течение `2 × TTL` запоздавшие сообщения копируются в FIFO; ровно на границе старый вход закрывается. После границы `CompleteMigration` воспроизводит FIFO через целевой координатор, который отсеивает устаревшие поколения; новый трафик хост направляет прямо в целевой маршрут после replay. Время измеряется монотонными метками, без фонового таймера. Перегрузка без TTL сохраняет прежний режим ручного переключения.
`AgentTurnLifecycleTests` покрывает полноту, дубликаты, таймаут, сигнал, replay и повтор после сбоя.
Сценарии: гонка enqueue/Advance, устаревшая команда в очереди, подмена идентичности, запрет недоступного ключа, некорректный DTO и отдельный отказ авторизации.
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
