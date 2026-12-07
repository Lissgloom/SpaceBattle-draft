# gameloop

## 1. Назначение
Игровой цикл и акторный рабочий поток с ограниченным FIFO-ящиком. Модуль также содержит прежние стратегии ограничения кванта.

## 2. Добавленные файлы
- Core/Loop/GameLoopCommand.cs
- Core/Loop/IGameLoop.cs
- Core/Loop/GameScheduler.cs
- Core/Loop/BoundedCommandQueue.cs, IWorkerMailbox.cs, IWorkerStop.cs
- Core/Loop/WorkerThreadLoop.cs, ServerThread.cs, IWorkerStart.cs
- Core/Loop/StartServerThreadCommand.cs, SoftStopCommand.cs, HardStopCommand.cs
- Core/Loop/RegisterLoopCanProceedInitializationCommand.cs
- Core/Loop/RegisterLoopCanProceedRuntimeCommand.cs
- Core/Loop/RegisterLoopCanProceedStandardCommand.cs
- Tests/Loop/GameLoopArchitectureTests.cs
- Tests/Loop/GameLoopBoundaryTests.cs
- Tests/Loop/GameLoopCommandTests.cs
- Tests/Loop/LoopStrategiesRegistrationTests.cs
- Tests/Loop/WorkerThreadTests.cs
- Tests/Loop/GameSchedulerTests.cs
- docs/gameloop.md

## 3. Публичные типы модуля
GameLoopCommand, IGameLoop, RegisterLoopCanProceedInitializationCommand, RegisterLoopCanProceedRuntimeCommand, RegisterLoopCanProceedStandardCommand.

## 4. Выполнение и решения аудита
Соберите отдельный `BoundedCommandQueue` и `WorkerThreadLoop` на каждый `ServerThread`. Внешний код отправляет команды через `ICommandReceiver`; полный или закрытый ящик отклоняет запись, не блокируя отправителя. Единственный потребитель спит на пустом ящике. `SoftStopCommand` закрывает приём и дренирует очередь, `HardStopCommand` отбрасывает ожидающие команды; уже взятая команда не прерывается. Ожидать завершение можно через `ServerThread.Completion`.

После успешной обработки ошибки команды цикл продолжает работу. Ошибка `CanProceed`/`FetchNext` останавливает цикл после обработки, а отказ самого обработчика завершает `Completion` с обеими причинами.

Для нескольких игр используйте `GameScheduler`: `AddGame` получает уникальный игровой `Scope` и возвращает ограниченный `ICommandReceiver`. Воркеры берут игры из ready FIFO по одному воркеру на игру. Квант ограничен числом команд и временем `TimeProvider`; нулевой бюджет выполняет одну команду. `Pause` действует между командами, `Wake` возвращает игру с работой в ready FIFO. `SoftStop` закрывает приём и дренирует также приостановленные игры. После дренажа `Completion` сообщает о сбоях обработчиков и инфраструктуры; инфраструктурный отказ закрывает очередь затронутой игры. Команды не прерываются принудительно.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Engine.Loop.CanProceed`
- `Engine.Loop.CanProceed.Init`
- `Engine.Loop.CanProceed.Runtime`
- `Engine.Loop.Container`
- `Engine.Loop.CurrentTick.Get`
- `Engine.Loop.FrameLimit`
- `Engine.Loop.StartTick.Get`
- `Engine.Loop.StartTick.Set`
- `IoC.Register`

## 6. Проверки
07.12.2026: Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 105; 494/494; 196/196.
После переноса хост направляет запоздавшие команды в `ForwardingGameProxy` и выделяет ему кванты до опустошения. Каждый квант пробует переслать голову FIFO без ожидания свободного места назначения; при отказе голова сохраняется. Буфер ограничен выделенной ёмкостью плюс удерживаемая голова; переполнение входа сигнализируется вызывающему коду. Обычные игры прокси не используют. Тест двух воркеров проверяет перекрёстную пересылку при заполненных очередях и доставку после освобождения места.
Сценарий конспекта 9: обработчик меняет реализацию и повторяет ту же операцию. Сбой повтора сохраняется вместе с первой ошибкой; планировщик продолжает выполнять очередь и сообщает обе ошибки через `Completion`.
Для планировщика проверены два воркера, очередь готовых игр, квант через границу `int`, пауза, пробуждение и дренаж всего сервера.
Проверены оба вида остановки, пробуждение пустого ящика, backpressure, сохранение ошибок обработчика и изоляция двух одновременно работающих Scope.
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
