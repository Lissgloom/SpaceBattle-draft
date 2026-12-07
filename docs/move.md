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

. Фабрика `Commands.Move` получает одну цель и разрешает `IMoving`.
. `MoveCommand` вычисляет `Position + Velocity` до записи позиции.
. Макростратегия разрешает список команд для той же цели и собирает их в `MacroCommand`.

Ключи: `Commands.Move`, `Macro.Move`, `Macro.Rotate`; поставщики `Adapters.IMoving`, `Specs.Move`, `Specs.Rotate`, базовый `Commands.Macro`. Спецификации могут переопределяться в игровом `Scope`.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон **до docs-прохода**: `1672bed`, **88 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 234/234 · 120/120. Повторный запуск не выполнялся.

Проверены переполнение, несовпадение размерности, отсутствие записи при ошибке чтения/вычисления, сбой сеттера и отсутствующая спецификация.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** роль `IMoving` и арифметика отделены от фабрики и конфигурации; командный контракт не требует IoC (SRP/ISP/DIP), шаги заменяемы (LSP/OCP). **Граница:** обычная макрокоманда не компенсирует предшествующие шаги, непрерывную траекторию не вычисляет.

- **Почему не присваивать Velocity как в черновом фрагменте?** Скорость — приращение, а не новая координата.
- **Что будет при переполнении?** `Point` выбрасывает исключение до сеттера.
- **Зачем два уровня Factory/Spec?** Ключ фабрики стабилен, последовательность меняется конфигурацией Scope.
