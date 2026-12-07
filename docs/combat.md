# combat

## 1. Назначение и связь с `С пар`

`5) 12.10.md` и `7) 26.10.md` §5–6 задают архитектуру отдельных игровых команд. Здесь на ней реализованы урон, отключение сущности и решение о конце игры.

## 2. Состав модуля

**Core**

- `Core/Combat/ApplyDamageCommand.cs`
- `Core/Combat/CheckGameOverCommand.cs`
- `Core/Combat/DisableEntityCommand.cs`
- `Core/Combat/IDamageApplicable.cs`
- `Core/Combat/IEntityDisableContext.cs`
- `Core/Combat/IGameOverCheckable.cs`
- `Core/Combat/RegisterIoCDependencyCombatCommand.cs`

**Tests**

- `Tests/Combat/CombatArchitectureTests.cs`
- `Tests/Combat/CombatBoundaryTests.cs`
- `Tests/Combat/CombatConstructorTests.cs`
- `Tests/Combat/CombatTests.cs`

## 3. Поток выполнения, IoC и Scope

. `ApplyDamageCommand` проверяет вход и уменьшает здоровье с нижней границей ноль.
. `DisableEntityCommand` исполняет план отключения через узкую роль.
. `CheckGameOverCommand` проверяет команды участников и публикует единый `GameOverResult`.

Ключи: `Commands.ApplyDamage`, `Commands.DisableEntity`, `Commands.CheckGameOver`; адаптеры: `Adapters.IDamageApplicable`, `Adapters.IEntityDisableContext`, `Adapters.IGameOverCheckable`. Хост предоставляет адаптеры в игровом `Scope`.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон **до docs-прохода**: `e575124`, **90 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 242/242 · 142/142. Повторный запуск не выполнялся.

Проверены отрицательное здоровье/урон, насыщение нулём, недопустимый план и команды участников без публикации результата, разрешение фабрик и выявление победителя по различным командам.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** урон, отключение и итог — разные узкие контракты; подстановка через адаптер, правила сборки вне команд (SOLID), глобального экземпляра нет. **Граница:** хост задаёт порядок и публикацию событий; единый результат не превращает три команды в транзакцию.

- **Два выживших одной команды — два победителя?** Нет, учитываются разные команды, не количество участников.
- **Где код реагирует на отрицательный урон?** В команде урона до записи здоровья.
- **Гарантирует ли результат откат Disable?** Нет, это независимая операция.
