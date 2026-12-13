# fuel

## 1. Назначение и связь с `С пар`

`2) 25.09.md`, `3) 28.09.md`, `7) 26.10.md` §6.2 и `10) 20.11.md`: проверка, расход и заправка отделены от движения; составное движение использует компенсации.

## 2. Состав модуля

**Core**

- `Core/Fuel/BurnFuelCommand.cs`
- `Core/Fuel/CheckFuelCommand.cs`
- `Core/Fuel/IFuelBurnable.cs`
- `Core/Fuel/IFuelCheckable.cs`
- `Core/Fuel/IRefuelable.cs`
- `Core/Fuel/MoveWithFuelOperation.cs`
- `Core/Fuel/RefuelCommand.cs`
- `Core/Fuel/RegisterIoCDependencyFuelCommand.cs`
- `Core/Fuel/RegisterIoCDependencyVelocityStrategyCommand.cs`
- `Core/Fuel/VelocityStrategy.cs`

**Tests**

- `Tests/Fuel/FuelArchitectureTests.cs`
- `Tests/Fuel/FuelBoundaryTests.cs`
- `Tests/Fuel/FuelConstructorTests.cs`
- `Tests/Fuel/FuelStagingTests.cs`
- `Tests/Fuel/FuelTests.cs`

## 3. Поток выполнения, IoC и Scope

. Фабрики строят команды над `IFuelCheckable`, `IFuelBurnable`, `IRefuelable`.
. Спецификация движения задаёт шаги; стратегия разрешает команды и адаптеры, а обратимые операции регистрируют компенсации до изменения.
. `TransactionalMacroCommand` выполняет план и при сбое пробует восстановить состояние.

- Полный регистратор в текущем Scope публикует `Commands.CheckFuel`, `Commands.BurnFuel`, `Commands.Refuel`, `Commands.TransactionalMacro`, `Specs.MoveWithFuel`, `Macro.MoveWithFuel`, `Fuel.Transaction.Check`, `Fuel.Transaction.Burn`, `Fuel.Transaction.Move`, `Fuel.Velocity.FromScalar` и `Strategies.Velocity`.
- Отдельный `RegisterIoCDependencyVelocityStrategyCommand` публикует только `Strategies.Velocity`.
- Адаптеры потребителя: `Adapters.IFuelCheckable`, `Adapters.IFuelBurnable` для движения и `Adapters.IRefuelable` для заправки. `Adapters.IMoving` и `Commands.Move` нужны только при отсутствии скалярной скорости.
- Вложенный `Apply` для атомарной цели требует общий `TransactionalGameItem` с открытой рамкой на текущем потоке. Сырая атомарная цель поддерживает только самостоятельный `Execute`; неатомарная цель получает компенсации без изоляции.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон: **139 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 492/492 · 276/276. Roslyn: 60 исходников, 0 комментариев, токены и директивы сохранены.

Регистратор публикует весь топливный пакет вместе с `Commands.TransactionalMacro` одной операцией. Фабрики отсекают неверную арность до обращения к адаптерам. Проверены недостаток топлива, отрицательные значения, заправка за пределом `int.MaxValue`, компенсация после отказа движения и после отказа атомарной публикации, а также разрешение скорости по дискретному углу и скалярной скорости.

Оба регистратора используют одну фабрику `dev`. `TransactionalMacroUsesTheDevContractInEitherRegistrationOrder` проверяет исполнение непустого и пустого планов, а также совпадение диагностики неверных аргументов в обоих порядках регистрации.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** три узкие роли, формула скорости и фабрики отдельно; стратегии расширяемы и заменяемы (SOLID), доменные команды не разрешают IoC. **Граница:** компенсация рассчитана на последовательного владельца, не охватывает произвольные внешние эффекты или неуспешный откат.

- **Почему не проверить и сжечь в одной команде?** Это разные возможности, а порядок задаёт план.
- **Достаточно ли обычной макрокоманды для отката?** Нет, она лишь останавливается на первом сбое.
- **Кто видит списанное топливо до Commit?** Только поток-владелец через `TransactionalGameItem`. Прямой вызов `Macro.MoveWithFuel.Execute()` открывает staging для атомарной цели; ручной запуск через `ExecuteInTransaction` с той же обёрткой сохраняет общий журнал. Неатомарные цели используют компенсации. Проверены отказы шага движения и публикации.
- **Нужен ли вектор в свойствах объекта?** Нет, если задан `Speed`: адаптер модуля читает `Angle` и `Speed` через `Fuel.Velocity.FromScalar` и `Strategies.Velocity`, а доменный шаг записывает `Position`. Общие `Commands.Move` и `Adapters.IMoving` не перерегистрируются.
- **Меняет ли Scope формулу скорости?** Да, при переопределении `Strategies.Velocity`; сам домен этого ключа не знает.
