# Модуль `storage`

## 1. Назначение

Модуль хранит игровые объекты по идентификаторам и переносит локальное состояние сессии вместе с FIFO команд. Снимок содержит данные и GUID-ссылки, а зависимости и ресурсы процесса восстанавливаются на стороне назначения (ЛР 3, ADR-007).

## 2. Компоненты и распределение обязанностей

| Компонент | Тип | Ответственность |
|---|---|---|
| `InMemoryGameRepository`, `IGameRepository` | Репозиторий и контракт | Хранят объекты и предоставляют операции над индексом. |
| `CreateGameEntityCommand`, `DeleteGameEntityCommand` | Команды | Сохраняют и удаляют объект через узкие роли. |
| `StorageGameSession` | Координатор | Ведёт FIFO, восстанавливает снимки и переключает владельца при переносе. |
| `StorageSnapshot`, `StorageCommandDescriptor` | Формат данных | Описывают версию снимка, объекты и очередь с устойчивыми идентификаторами. |
| `StorageCommandLink`, `StorageCommandLinkCodec` | Ссылка и кодек | Восстанавливают доступ к команде по GUID без извлечения элемента FIFO. |
| `IStorageProfile`, `IStorageValueCodec`, `IStorageCommandCodec` | Контракты | Задают схему, настройки и правила восстановления данных и команд. |
| `RegisterStorageDependenciesCommand` | Регистратор | Публикует операции над репозиторием в текущем `Scope`. |

## 3. Ключи IoC и внешние зависимости

- Регистратор публикует `Game.Repository`, `Game.Entity.Get`, `Game.Entity.Add`, `Game.Entity.Remove`. Нужны `Game.Repository.Factory`, `Adapters.GameEntityCreate` и `Adapters.GameEntityDelete`.
- Сессия публикует `Storage.CommandLink` в дочернем `Scope`. Хост предоставляет `Storage.Profiles.<id>`, `Storage.Values.<id>` и `Storage.Commands.<id>`.

## 4. Гарантии и границы

1. Команды репозитория используют узкие роли без IoC в `Execute()`. Профили и кодеки расширяют формат без изменения сессии; команды и ссылки исполняются в её `Scope`.
2. Хвост FIFO декодируется до переключения владельца. При отказе источник сохраняет очередь, а подготовленное назначение навсегда теряет право исполнения (`Aborted`).
3. Согласованность снимка требует, чтобы хост не менял объекты в обход сессии. Вложенные `Save` и `Transfer` из команд и кодеков отклоняются до снимка и смены владельца. Вызовы под блокировкой не должны ожидать операцию, которой нужна та же блокировка. Сетевой карантин находится вне модуля.

4. `StorageGameSession.Entities` и декодеры получают `IGameEntityReader`. `Retrieve` и `Game.Entity.Get` возвращают одну живую проекцию `IReadOnlyGameItem` на объект. Её нельзя привести к `IGameItem` или `IAtomicGameItem`. Изменения владельца видны при чтении. Вложенные значения не копируются. Хост сериализует записи с выполнением команд, `Save` и `Transfer`, чтобы свойства, ссылки и FIFO относились к одному состоянию. Для изменения свойств профиль отдельно связывает команды с ролью записи.

## 5. Проверка

Запустите `dotnet build SpaceBattle.sln --configuration Release -warnaserror`, затем `dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage` и `python .github/scripts/check-coverage.py ./coverage`.

## 6. Пример задания и проверки

Вызовите ошибку при декодировании последней команды хвоста. Сохраните снимок источника и исполните его очередь.

`FailedCutoverPermanentlyAbortsEvenAnEscapedDestination` проверяет исходный идентификатор головы, порядок изменений счётчика 5 → 7 → 10 → 14 и отказ назначения при выполнении команды или ссылки. См. [тесты модуля](../Tests/Storage/StorageSessionTransferTests.cs).
