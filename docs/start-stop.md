# Модуль `start-stop`

## 1. Назначение

Модуль запускает, повторяет и останавливает длительные операции через очередь команд (ЛР 2, задачи 14-20). Остановка деактивирует прокси без поиска в очереди.

## 2. Компоненты и распределение обязанностей

| Компонент | Тип | Ответственность |
|---|---|---|
| `SendCommand`, `ISendable` | Команда и роль | Передают исходную команду указанному приёмнику. |
| `CommandInjectableCommand`, `ICommandInjectable` | Прокси и контракт | Подменяют действие за стабильной ссылкой и необратимо деактивируют прокси. |
| `StartCommand`, `IStartable` | Команда и роль | Внедряют действие, ставят прокси в очередь и сохраняют активную ссылку. |
| `StopCommand`, `IStoppable` | Команда и роль | Деактивируют текущий прокси и очищают ссылку. |
| `RepeaterCommand`, `IQueuedLifecycle` | Повторитель и контракт привязки | Резервирует попытку, выполняет шаг и при необходимости ставит прокси в очередь снова. |

## 3. Ключи IoC и внешние зависимости

- `RegisterIoCDependencySendCommand` публикует `Commands.Send`; нужен внешний `Adapters.ISendable`.
- `RegisterDependencyCommandInjectableCommand` публикует `Commands.CommandInjectable`. Каждое разрешение создаёт новый прокси, доступный как `ICommand`, `ICommandInjectable` или `CommandInjectableCommand`.
- `RegisterIoCDependencyActionsStartCommand` и `RegisterIoCDependencyActionsStopCommand` публикуют `Actions.Start` и `Actions.Stop`. Нужны `Adapters.IStartable` и `Adapters.IStoppable` соответственно.

## 4. Гарантии и границы

1. Предметные команды принимают по одной роли без IoC в `Execute()`. Регистраторы публикуют зависимости в текущем `Scope`.
2. Stop выполняет постоянное число операций независимо от длины очереди. Повторитель защищает резервирование попытки, но остановка не прерывает начатый шаг и при гонке в очереди может остаться уже неактивный прокси.
3. При отказе запуска прокси деактивируется, но операция с очередью и активной ссылкой не является единой транзакцией. Хост сериализует Start, Stop и исполнение очереди.

4. Через `IQueuedLifecycle.Bind` повторитель проверяет идентичность прокси и получает действие завершения. При ошибке шага, отказе повторной постановки или исчерпании попыток (включая нулевой лимит) он деактивирует прокси и очищает `ActiveCommand` только при совпадении ссылок. Ошибка передаётся вызывающему коду. Сразу разрешён новый `Start` со свежим прокси без промежуточного `Stop`.

## 5. Проверка

Запустите `dotnet build SpaceBattle.sln --configuration Release -warnaserror`, затем `dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage` и `python .github/scripts/check-coverage.py ./coverage`.

## 6. Пример задания и проверки

Запустите операцию через очередь, вызовите сбой шага и запустите следующую операцию. Повторите с заменой прокси до выхода из старого шага.

`FailedStepAllowsRestartAndCannotClearReplacement` проверяет сохранение новой ссылки и её очистку после последней попытки. См. [тесты модуля](../Tests/Lifecycle/RepeaterLifecycleTests.cs).
