# server-messaging: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `ee06536f7df1e9e7602fbf9b5f032074c9ef605a`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

JSON-сообщения состояния/действий, сборка WebSocket-фрагментов, отсев устаревших поколений и повторного действия агента в ходе. Это транспортный модуль, не аутентификация.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Messaging/AgentActionMessage.cs` — `AgentActionMessage`.
- `Core/Messaging/AgentTurnCoordinator.cs` — `AgentTurnCoordinator`.
- `Core/Messaging/GameGenerationState.cs` — `GameGenerationState`.
- `Core/Messaging/GameStateSnapshot.cs` — `GameStateSnapshot`.
- `Core/Messaging/IAgentActionRouter.cs` — `IAgentActionRouter`.
- `Core/Messaging/IGenerationValidator.cs` — `IGenerationValidator`.
- `Core/Messaging/IMessageSerializer.cs` — `IMessageSerializer`.
- `Core/Messaging/IWebSocketMessageContext.cs` — `IWebSocketMessageContext`.
- `Core/Messaging/JsonMessageSerializer.cs` — `JsonMessageSerializer`.
- `Core/Messaging/RegisterMessagingDependenciesCommand.cs` — `RegisterMessagingDependenciesCommand`.
- `Core/Messaging/WebSocketMessageHandler.cs` — `WebSocketMessageHandler`.
- `Tests/Messaging/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Messaging/MessagingTests.cs` — `MessagingTests`.
- `Tests/Messaging/WebSocketBoundaryTests.cs` — `WebSocketBoundaryTests`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

RegisterMessagingDependenciesCommand добавляет Messaging.Serializer, Messaging.GenerationState.Create, Messaging.Coordinator и Messaging.Handler. Для Coordinator нужны Messaging.GenerationValidator и Messaging.Router; Handler получает Adapters.IWebSocketMessageContext. RunAsync собирает text-фрагменты с лимитом размера, Deserialize вызывает AgentTurnCoordinator.Accept. Accept проверяет generation, отмечает (GameId, AgentId), вызывает Route; при ошибке снимает отметку. GameGenerationState.Advance допускает только рост.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

MessagingTests покрывает JSON, stale/duplicate, retry маршрутизации, фрагменты, close, cancellation, переполнение размера и разрыв соединения. WebSocketBoundaryTests покрывает CloseOutput, binary/bad JSON с Abort, повторный запуск после cancellation, лимиты и IOException/ObjectDisposedException. Асинхронные тесты не используют игровой IoC после await; их IocFixture локален, но ThreadLocal нельзя считать async-контекстом.

### Навигация по тестам

- `Tests/Messaging/ArchitectureContractTests.cs`: `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
- `Tests/Messaging/MessagingTests.cs`: `JsonRoundtripWithoutBinaries`, `StaleAndDuplicateTurnsAreRejected`, `FailedRoutingMayBeRetried`, `ConstructorsRejectNull`, `DependenciesAreRegistered`, `DisconnectsAreReportedIncluding10053`, `CloseFrameEndsLoop`, `FragmentedJsonIsReassembled`, `CancellationPropagates`, `OversizedMessagesAreRejected`.
- `Tests/Messaging/WebSocketBoundaryTests.cs`: `GenerationStateRejectsNegativeAndUnknownGameIsNotCurrent`, `CloseReceivedSendsCloseOutput`, `InvalidPayloadAbortsSocket`, `CancellationDuringReceivePropagatesAndGateIsReleased`, `InvalidLimitThrows`, `TransportFailureIsReported`.

IoC-тесты владеют экземпляром IocFixture (контейнер и дочерний Scope на экземпляр теста,
Dispose восстанавливает Scope и освобождает контейнер). Остальные тесты используют
локальные объекты/Moq и не нуждаются в искусственном Scope. Статические helpers создают
локальные данные, общих изменяемых тестовых полей не обнаружено. Зависимостей исходников
Tests от .git/coverage-six, жёстких пользовательских путей и порядка запуска не найдено.

Выполнено из корня репозитория:

```shell
dotnet build SpaceBattle.sln -c Release -warnaserror
dotnet test Tests/SpaceBattle.Tests.csproj -c Release --no-build
```

Локально Windows, SDK 10.0.300: сборка без предупреждений/ошибок; тесты
**79/79**, не выполнено: 0.
TRX и логи находятся локально в .git/architecture-audit, в коммит не включены.
Coverage заново не измерялся. CI/PR и Linux-runner в этом аудите не проверялись.

## 5. Проверка по «Отче наш» и нюансы

### Проверенные инварианты

- **OCP:** git diff --name-status dev даёт только A вне этого документа; Core/Tests/CI
  базы не изменены, старых копий базовых типов по альтернативным путям внутри ветки нет.
  Повторы типов МЕЖДУ независимыми ветками перечислены ниже и требуют отдельной интеграции.
- **SRP/ISP/DIP:** нет конкретных игровых классов Ship/Asteroid/Bullet/Bag/Backpack;
  команды используют роли. Предметные строки в тестах — примеры данных, не классы.
  Конкретные инфраструктурные зависимости и спорные границы интерфейсов отмечены ниже.
- **Состояние:** нет Singleton, static ServiceLocator, пользовательских mutable static
  словарей/счётчиков. Чистые static-методы, const и неизменяемые примитивы допустимы.
  Архитектурный reflection-тест фильтрует compiler-generated types и не является
  полноценным доказательством: выполнен и ручной просмотр исходников.
- **Команды:** игровые команды имеют суффикс Command, реализуют void Execute(),
  принимают один интерфейс с проверкой null и не вызывают Resolve напрямую в Execute.
  Базовые ActionCommand/EmptyCommand/MacroCommand — инфраструктура композиции;
  регистраторы, фабрики, адаптеры, scope-обёртки и тестовые helpers — не игровые команды.
  Разрешённый Resolve в адаптере не делает игровую команду service locator.
- **Изоляция:** собственный контейнер/Scope либо локальные объекты; нет общих локальных
  файлов и глобального состояния. Пройденные тесты не доказывают транзакционность и
  конкурентную безопасность или отсутствие всех возможных межмодульных конфликтов.

### Конкретные замечания и условия стыковки

Игровых ICommand здесь нет; Handler и Coordinator — инфраструктура с отдельными протоколами, правило одного параметра игровой команды к ним неприменимо. Спорное DIP: IWebSocketMessageContext.Coordinator возвращает concrete AgentTurnCoordinator (и конкретный WebSocket транспорта). Messaging.Coordinator создаёт НОВЫЙ coordinator на Resolve: для dedup нужен один экземпляр на игру/поток и согласованное время жизни validator. SemaphoreSlim защищает только один handler, не общий coordinator между соединениями; HashSet/Dictionary не синхронизированы. Клиентские AgentId/CommandKey НЕ являются доверенной идентичностью/allowlist; нужны auth и безопасный router. При частичной мутации в Route и исключении retry способен повторить эффект. Scope нельзя удерживать через await: в очередь передавать данные/команду с явным игровым Scope, выполнять на игровом worker. Не заявлять exactly-once.

Замечания зафиксированы, но исходники намеренно не исправлялись: этот этап меняет только
документ. Независимые build/test не заменяют интеграционные тесты общего namespace,
IoC-ключей, времени жизни объектов и отказов между несколькими изменениями состояния.

### ????? ?????? ?????????????? ?????? ??????

?? ???? 13 ?????? ???? Tests/<??????>/ArchitectureContractTests.cs ?????????
???? ? ??? ?? SpaceBattle.Tests.ArchitectureContractTests. ? fuel/combat/game-builder
????? ??????????? SpaceBattle.Tests.ConstructorTests; ? storage/collisions/auth ?
CollisionTreeTests (? storage ???? Tests/Storage/CollisionTreeCoverageTests.cs).
?????? ????? ?? ??????? namespace. ??? ?????????? ????????? ?????? ????? ?????????
?????????? ????? ? ???????; ??????? ????????????? ????? ????? ?? ????????. ???????
(????? ????? ????? ????? ??????????, ?????????? ?????/namespace ?????? ???? ?????
?????????? ?????????? ? ????????? ?????????????? ???????) ??????????? ??? ???????
??????, ? ?? ??????? ???????????? ????? ? ???? ??????. ??????????? ?? ???? ?????
????? ????????????, ?? ?????????? ??????????? ?????? ???????????? ??? diff.
