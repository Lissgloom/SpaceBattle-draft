# move

## 1. Назначение и связь с `С пар`

`1) 11.09.md`, стр. 2–7, `2) 25.09.md`, `3) 28.09.md`: движение, адаптация свойств и композиция по списку ключей. Каноническое имя свойства — `Position`, не `Location`.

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

## 4. Тесты и проверенные сценарии

Команды прогона и формат результатов — в [README](../README.md#модули-и-проверенная-база). Снимок Фазы 1 определяется коммитом `fix(move): publish macro factories atomically, test cycle rejection and harden tests`.

Release `-warnaserror`: 0/0. Тесты: 109/109, без пропусков. `SpaceBattle.Lib`: Line 349/349, Branch 172/172.

Проверены переполнение, несовпадение размерности, отсутствие записи при ошибке чтения/вычисления, сбой сеттера и отсутствующая спецификация.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** роль `IMoving` и арифметика отделены от фабрики и конфигурации; командный контракт не требует IoC (SRP/ISP/DIP), шаги заменяемы (LSP/OCP). **Граница:** обычная макрокоманда не компенсирует предшествующие шаги, непрерывную траекторию не вычисляет.

- **Почему не присваивать Velocity как в черновом фрагменте?** Скорость — приращение, а не новая координата.
- **Что будет при переполнении?** `Point` выбрасывает исключение до сеттера.
- **Зачем два уровня Factory/Spec?** Ключ фабрики стабилен, последовательность меняется конфигурацией Scope.
