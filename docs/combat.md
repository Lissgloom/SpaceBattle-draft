# combat

## 1. Назначение и связь с `С пар`

`5) 12.10.md` и `7) 26.10.md` §5–6 задают архитектуру отдельных игровых команд. Здесь на ней реализованы урон, отключение сущности и решение о конце игры.

## 2. Состав модуля

**Core**

- `Core/Combat/ApplyDamageCommand.cs`
- `Core/Combat/CheckGameOverCommand.cs`
- `Core/Combat/CombatTurnCommand.cs` (`ICombatTurnContext`)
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
- `Tests/Combat/CombatTurnTests.cs`

## 3. Поток выполнения, IoC и Scope

. `ApplyDamageCommand` проверяет вход и уменьшает здоровье с нижней границей ноль.
. `DisableEntityCommand` исполняет план отключения через узкую роль.
. `CheckGameOverCommand` проверяет команды участников и публикует единый `GameOverResult`.

Ключи: `Commands.ApplyDamage`, `Commands.DisableEntity`, `Commands.CheckGameOver`, `Commands.Combat.Turn`; адаптеры: `Adapters.IDamageApplicable`, `Adapters.IEntityDisableContext`, `Adapters.IGameOverCheckable`. Фабрика хода принимает `TransactionalGameItem` и собирает три шага над ним. Адаптеры хоста читают и записывают через тот же журнал.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон: **98 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 311/311 · 170/170.

Проверены отрицательное здоровье/урон, насыщение нулём, недопустимый план и команды участников без публикации результата, разрешение фабрик и выявление победителя по различным командам.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** урон, отключение и итог — разные узкие контракты; правила сборки вне команд. Тест хода проверяет, что отказ после подготовки исхода оставляет исходный `GameItem` без изменений. При успехе штатный `GameItem` публикует здоровье, активность и исход одним пакетом. Побочные эффекты вне журнала (например, рассылка событий) в эту гарантию не входят; их следует выполнять после фиксации.

- **Два выживших одной команды — два победителя?** Нет, учитываются разные команды, не количество участников.
- **Где код реагирует на отрицательный урон?** В команде урона до записи здоровья.
- **Что откатывается при отказе?** Весь ход, если шаги записывают свойства в один `TransactionalGameItem`; вызов отдельной команды не начинает транзакцию.
