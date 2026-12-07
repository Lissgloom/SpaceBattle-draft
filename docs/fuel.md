# fuel

## 1. Назначение
Проверка, списание и заправка топлива.

## 2. Добавленные файлы
- Core/Fuel/BurnFuelCommand.cs
- Core/Fuel/CheckFuelCommand.cs
- Core/Fuel/IFuelBurnable.cs
- Core/Fuel/IFuelCheckable.cs
- Core/Fuel/MoveWithFuelOperation.cs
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
`Specs.MoveWithFuel` задаёт этапы `Fuel.Transaction.Check`, `Fuel.Transaction.Burn`, `Fuel.Transaction.Move`. Фабрика `Macro.MoveWithFuel` собирает их через `Commands.TransactionalMacro`. Перед списанием и движением этапы регистрируют восстановление исходных значений. Хост должен предоставить `Adapters.IMoving` и `Commands.Move`; они должны работать с одним состоянием. `Strategies.Velocity` создаёт 2D Vector.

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
07.12.2026: Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 94; 264/264; 156/156.
Проверены успех, отказ до списания и откат после несовпадения размерностей, переполнения и частично изменившего позицию сеттера.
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
Компенсация рассчитана на последовательное исполнение: адаптеры должны позволять вернуть исходные значения. Если восстановление само выбрасывает исключение, журнал сообщает обе ошибки и продолжает оставшиеся компенсации.
