# gameloop

## 1. Назначение
Синхронный игровой цикл и ограничение кванта.

## 2. Добавленные файлы
- Core/Loop/GameLoopCommand.cs
- Core/Loop/IGameLoop.cs
- Core/Loop/RegisterLoopCanProceedInitializationCommand.cs
- Core/Loop/RegisterLoopCanProceedRuntimeCommand.cs
- Core/Loop/RegisterLoopCanProceedStandardCommand.cs
- Tests/Loop/GameLoopArchitectureTests.cs
- Tests/Loop/GameLoopBoundaryTests.cs
- Tests/Loop/GameLoopCommandTests.cs
- Tests/Loop/LoopStrategiesRegistrationTests.cs
- docs/gameloop.md

## 3. Публичные типы модуля
GameLoopCommand, IGameLoop, RegisterLoopCanProceedInitializationCommand, RegisterLoopCanProceedRuntimeCommand, RegisterLoopCanProceedStandardCommand.

## 4. Выполнение и решения аудита
Общий ICommandContainer из dev. Разность тиков через long. CanProceed/FetchNext/Execute находятся в try. HandleError принимает ICommand?: null обозначает инфраструктурную ошибку, после неё цикл останавливается без busy-loop. После ошибки команды и успешного handler продолжает. Ошибки handler выходят наружу.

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
23.11.2026: dotnet restore; Release -warnaserror --no-restore, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 72; 214/214; 94/94.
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
