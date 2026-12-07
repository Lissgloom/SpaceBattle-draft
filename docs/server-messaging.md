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
Хост создаёт `TrustedAgentActionRouter` с доверенными ID игры и агента из аутентифицированной сессии и явным списком фабрик команд, затем передаёт его как `Messaging.Router`. Ключ клиента не разрешается напрямую через IoC. Координатор и очередь применения должны использовать один `IGenerationValidator`. Проверка поколения, дедупликация в координаторе и enqueue сериализованы с `Advance`; воркер повторно проверяет поколение под той же блокировкой перед выполнением. `Receive` должен быть коротким, неблокирующим и не выполнять команду сам. Команда не должна ждать операции, которой нужна та же блокировка. Дедупликация — в памяти одного координатора по игре, поколению и агенту, не durable exactly-once. Общий барьер и перенос с буферизацией пока не реализованы.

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
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 99; 275/275; 152/152.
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
