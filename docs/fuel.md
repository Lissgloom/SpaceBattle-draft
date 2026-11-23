# fuel

## 1. Назначение
Проверка, списание и заправка топлива.

## 2. Добавленные файлы
- Core/Fuel/BurnFuelCommand.cs
- Core/Fuel/CheckFuelCommand.cs
- Core/Fuel/IFuelBurnable.cs
- Core/Fuel/IFuelCheckable.cs
- Core/Fuel/IRefuelable.cs
- Core/Fuel/RefuelCommand.cs
- Core/Fuel/RegisterIoCDependencyFuelCommand.cs
- Core/Fuel/RegisterIoCDependencyVelocityStrategyCommand.cs
- Core/Fuel/VelocityStrategy.cs
- Tests/Fuel/FuelArchitectureTests.cs
- Tests/Fuel/FuelBoundaryTests.cs
- Tests/Fuel/FuelConstructorTests.cs
- Tests/Fuel/FuelTests.cs
- docs/fuel.md

## 3. Публичные типы модуля
BurnFuelCommand, CheckFuelCommand, IFuelBurnable, IFuelCheckable, IRefuelable, RefuelCommand, RegisterIoCDependencyFuelCommand, RegisterIoCDependencyVelocityStrategyCommand, VelocityStrategy.

## 4. Выполнение и решения аудита
IFuelCheckable только читает; IFuelBurnable списывает. Значения читаются до мутации. Specs.MoveWithFuel: CheckFuel, BurnFuel, Move. Макрос не откатывает топливо при последующей ошибке Move. Strategies.Velocity создаёт 2D Vector.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Adapters.IFuelBurnable`
- `Adapters.IFuelCheckable`
- `Adapters.IRefuelable`
- `Commands.BurnFuel`
- `Commands.CheckFuel`
- `Commands.Move`
- `Commands.Refuel`
- `IoC.Register`
- `Macro.MoveWithFuel`
- `Specs.MoveWithFuel`
- `Strategies.Velocity`

## 6. Проверки
23.11.2026: dotnet restore; Release -warnaserror --no-restore, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 75; 161/161; 124/124.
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
