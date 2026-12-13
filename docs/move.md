# move

## 1. Назначение и связь с `С пар`

`1) 11.09.md`, стр. 2–7, `2) 25.09.md`, `3) 28.09.md`: движение, адаптация свойств и композиция по списку ключей. Каноническое имя свойства — `Position`, не `Location`.

Используется `Position`, а не черновое `Location`: `Position + Velocity` однозначно задаёт применение вектора смещения.

## 2. Состав модуля

**Core**

- `Core/Movement/MoveCommand.cs`
- `Core/Movement/RegisterIoCDependencyMacroMoveRotateCommand.cs`
- `Core/Movement/RegisterIoCDependencyMoveCommand.cs`

**Tests**

- `Tests/Movement/MoveArchitectureTests.cs`
- `Tests/Movement/MoveBoundaryTests.cs`
- `Tests/Movement/MoveCommandTests.cs`
- `Tests/Movement/RegisterIoCDependencyMacroMoveRotateCommandTests.cs`
- `Tests/Movement/RegisterIoCDependencyMoveCommandTests.cs`

## 3. Поток выполнения, IoC и Scope

1. Фабрика `Commands.Move` требует ровно одну ненулевую цель до разрешения `Adapters.IMoving`.
2. `MoveCommand` вычисляет `Position + Velocity` до записи позиции.
3. `Macro.Move` и `Macro.Rotate` публикуются одним пакетом. Сборка использует закреплённую версию Scope, отклоняет циклы и допускает повтор листовой команды.

Ключи: `Commands.Move`, `Macro.Move`, `Macro.Rotate`; поставщики `Adapters.IMoving`, `Specs.Move`, `Specs.Rotate`, базовый `Commands.Macro`. Спецификации могут переопределяться в игровом `Scope`.

Стек активных спецификаций отклоняет циклы, но допускает повтор листовой команды (см. [ADR-005](../ADR.md#adr-005)).

## 4. Тесты и проверенные сценарии

Исторический Release-снимок `72d17debc093bf226d9852a6ad6a9602bf17664e` (см. прежний аудит README): **116 тестов**, без падений и пропусков; `-warnaserror` 0/0; `SpaceBattle.Lib` Line 396/396, Branch 204/204. Этот docs-only коммит не включает новый прогон.

Проверены переполнение, несовпадение размерности, отсутствие записи при ошибке чтения/вычисления, сбой сеттера и отсутствующая спецификация.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** роль `IMoving` и арифметика отделены от фабрики и конфигурации; командный контракт не требует IoC (SRP/ISP/DIP), шаги заменяемы (LSP/OCP). **Граница:** обычная макрокоманда не компенсирует предшествующие шаги, непрерывную траекторию не вычисляет.

- **Почему не присваивать Velocity как в черновом фрагменте?** Скорость — приращение, а не новая координата.
- **Что будет при переполнении?** `Point` выбрасывает исключение до сеттера.
- **Зачем два уровня Factory/Spec?** Ключ фабрики стабилен, последовательность меняется конфигурацией Scope.
