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
. `DisableEntityCommand` через узкую роль отключает объект с нулевым здоровьем. План принадлежит `CombatTurnCommand`: пустой план или `null`-шаг отвергается до выполнения.
. `CheckGameOverCommand` проверяет команды участников и вызывает `StageResult`: адаптер записывает неизменяемый `GameOverResult` по `GameOverResult.PropertyName` в тот же журнал, не уведомляя внешних получателей.

Ключи одного атомарного пакета: `Commands.ApplyDamage`, `Commands.DisableEntity`, `Commands.CheckGameOver`, `Commands.Combat.Turn`; адаптеры: `Adapters.IDamageApplicable`, `Adapters.IEntityDisableContext`, `Adapters.IGameOverCheckable`. Фабрика хода принимает `TransactionalGameItem` и необязательный `IGameOverObserver`. После успешной фиксации ход передаёт наблюдателю один сохранённый результат; ошибка доставки не откатывает совершённый ход.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон: **128 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 465/465 · 256/256. Roslyn: 56 исходников, 0 комментариев, токены и директивы сохранены.

Проверены отрицательное здоровье/урон, насыщение нулём, недопустимый план и команды участников без публикации результата, разрешение фабрик и выявление победителя по различным командам.

Ход захватывает неизменяемый результат под владением транзакцией и передаёт его наблюдателю после фиксации, даже если другой ход уже опубликовал новый результат. Ошибка наблюдателя оборачивается в `CombatNotificationException` с исходной причиной; повторять доменный ход при этой ошибке не нужно.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** урон, отключение, стадирование итога и внешнее уведомление — разные роли. `TurnNotifiesOnlyAfterEveryStepAndCommitSucceed` проверяет, что отказ шага или `IAtomicGameItem.Publish` сохраняет исходный `GameItem`, выполняет компенсацию и не вызывает наблюдателя. При успехе наблюдатель получает уже опубликованный результат.

- **Два выживших одной команды — два победителя?** Нет, учитываются разные команды, не количество участников.
- **Где код реагирует на отрицательный урон?** В команде урона до записи здоровья.
- **Что откатывается при отказе?** Весь ход, если шаги записывают свойства в один `TransactionalGameItem`; вызов отдельной команды не начинает транзакцию.
