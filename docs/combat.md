# Модуль `combat`

## 1. Назначение

Модуль применяет урон, выводит из строя цели с нулевым здоровьем и определяет исход боя по оставшимся активным флотилиям. Изменения одного боевого хода публикуются через журнал свойств (ADR-005, ADR-010).

## 2. Компоненты и распределение обязанностей

| Компонент | Тип | Ответственность |
|---|---|---|
| `ApplyDamageCommand`, `IDamageApplicable` | Команда и роль | Уменьшают здоровье, ограничивая результат нулём. |
| `DisableEntityCommand`, `IEntityDisableContext` | Команда и роль | Деактивируют цель при нулевом здоровье. |
| `DisableOnImpactCommand`, `IFatalImpactTarget` | Команда и роль | Деактивируют цель независимо от здоровья. |
| `CheckGameOverCommand`, `IGameOverCheckable` | Команда и роль | По различным активным флотилиям определяют и сохраняют исход. |
| `GameOverResult`, `IGameOverObserver` | Снимок и контракт | Представляют исход хода и способ его передачи. |
| `CombatTurnCommand`, `ICombatTurnContext` | Координатор и контракт | Передают план в `ICombatTurnSession` и уведомляют после commit. |
| `CombatTurnSession` | Сессия хода | Завершает план обязательным расчётом исхода в журнале. |
| `CombatNotificationException` | Исключение | Отличает сбой уведомления от отказа самого хода. |
| `RegisterIoCDependencyCombatCommand` | Регистратор | Публикует фабрики отдельных операций и боевого хода. |

## 3. Ключи IoC и внешние зависимости

- Регистратор публикует `Commands.ApplyDamage`, `Commands.DisableEntity`, `Commands.CheckGameOver`, `Commands.Combat.Turn` и `Commands.Combat.FatalImpact`.
- Хост предоставляет `Adapters.IDamageApplicable`, `Adapters.IEntityDisableContext`, `Adapters.IGameOverCheckable` и `Adapters.IFatalImpactTarget`. Для фабрик хода нужен `TransactionalGameItem` с атомарной публикацией; наблюдатель передаётся по необходимости.

## 4. Гарантии и границы

1. Команды получают по одной роли и исполняются без обращения к IoC. Адаптеры определяют источник урона и связывают шаги с общим журналом.
2. Ход уведомляет только после успешной публикации и передаёт снимок именно своего хода. Ошибка наблюдателя не отменяет commit; порядок доставки уведомлений при конкуренции не гарантирован.
3. Фатальный ход отключает цель без изменения здоровья и сразу проверяет исход боя в том же журнале. Хост определяет, какое событие вызывает фатальный ход; зависимости от обнаружения столкновений нет.

4. `ICombatTurnSession.Execute` возвращает `GameOverResult` только после commit. После произвольных шагов сессия вызывает `IGameOverCheckCommand.EvaluateAndStage()` и до `Publish` сверяет ссылку в журнале с только что вычисленным снимком. Даже равный по значению старый исход приводит к откату, в том числе без наблюдателя.

Обе фабрики хода разрешают Commands.CheckGameOver по интерфейсу IGameOverCheckCommand. Декоратор должен вернуть тот же свежий объект, который записан в журнал. Вложенные MacroCommand передают общий ITransactionContext каждому ITransactionalOperation. При отказе Publish журнал отменяет внешние эффекты таких шагов, включая расход боезапаса и запись снаряда. Обычные ICommand сами отвечают за внешние эффекты.

## 5. Проверка

Запустите `dotnet build SpaceBattle.sln --configuration Release -warnaserror`, затем `dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage` и `python .github/scripts/check-coverage.py ./coverage`.

## 6. Пример задания и проверки

Сохраните победу флотилии A, затем измените здоровье в новом ходе и пропустите запись нового исхода.

В `MissingFreshOutcomeRejectsTurnBeforePublish` ожидается исключение. Здоровье и прежний снимок сохраняются, публикаций и уведомлений нет. См. [тесты модуля](../Tests/Combat/CombatTurnTests.cs).

Включите после урона штатный Commands.FireWithAmmo. Отклоните Publish и проверьте здоровье 10, один патрон, пустой реестр и отсутствие уведомления. Повторите с декоратором проверки исхода и успешным Publish. Сравните опубликованный результат и аргумент наблюдателя по ссылке.
