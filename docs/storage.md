# storage

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, `7) 26.10.md` §3–5 и `Диктофон 23.11.md` §4: репозиторий и перенос состояния по стабильным идентификаторам. Снимок описывает данные, а не живые ресурсы процесса.

## 2. Состав модуля

**Core**

- `Core/Storage/CreateGameEntityCommand.cs`
- `Core/Storage/DeleteGameEntityCommand.cs`
- `Core/Storage/IGameEntityCreate.cs`
- `Core/Storage/IGameEntityDelete.cs`
- `Core/Storage/IGameEntityReader.cs`
- `Core/Storage/IGameEntityRemover.cs`
- `Core/Storage/IGameEntityWriter.cs`
- `Core/Storage/IGameRepository.cs`
- `Core/Storage/InMemoryGameRepository.cs`
- `Core/Storage/RegisterStorageDependenciesCommand.cs`
- `Core/Storage/StorageCommandLink.cs`
- `Core/Storage/StorageGameSession.cs`
- `Core/Storage/StorageSnapshot.cs`

**Tests**

- `Tests/Storage/CreateGameEntityCommandTests.cs`
- `Tests/Storage/DeleteGameEntityCommandTests.cs`
- `Tests/Storage/InMemoryGameRepositoryTests.cs`
- `Tests/Storage/StorageArchitectureTests.cs`
- `Tests/Storage/StorageLifetimeTests.cs`
- `Tests/Storage/StorageRegistrationTests.cs`
- `Tests/Storage/StorageSessionTransferTests.cs`
- `docs/storage.md`

## 3. Поток выполнения, IoC и Scope

- `StorageGameSession` останавливает исполнение на границе команды, снимает сущности и FIFO и делает перенос через callback.
- До разрешения профиля проверяются JSON, отсутствие повторных полей, версия схемы (отсутствующая версия трактуется как 1), явные уникальные ID сущностей и FIFO, структура свойств и ненулевые payload команд. Кодеки интерпретируют ссылки при декодировании в приватном дочернем Scope; висячая ссылка через `Storage.CommandLink` даёт `FormatException` до восстановления runtime-полей и возврата сессии. Механизм не записывает в родительский Scope или существующий репозиторий и восстанавливает текущий Scope даже при отказе.
- Callback `Transfer` получает одноразовую функцию подготовки назначения (`prepare(destinationScope)`). Сессия и её ссылки не исполняют команды до cutover. Поздние дескрипторы декодируются и проверяются всем пакетом до добавления в FIFO; затем под блокировками источник закрывается, а назначение активируется. При отказе callback или хвоста очередь назначения очищается, и оно остаётся необратимо отменённым, даже если ссылка на него вышла из callback. Источник сохраняет FIFO и возобновляет исполнение. Сетевой транспорт и обратимость произвольных побочных эффектов кодеков не входят в контракт модуля.

Репозиторий: `Game.Repository`, `Game.Repository.Factory`, `Game.Entity.Add`, `Game.Entity.Get`, `Game.Entity.Remove`, входные `Adapters.GameEntityCreate`, `Adapters.GameEntityDelete`. Профиль предоставляет `Storage.Profiles.<id>`, `Storage.Values.<id>`, `Storage.Commands.<id>`; сессия публикует `Storage.CommandLink` внутри целевого Scope.

Регистратор публикует четыре ключа одним пакетом; фабрики проверяют аргументы до обращения к зависимостям. Удаление отсутствующего ID возвращает `KeyNotFoundException` без записи. Архитектурные тесты используют общий `ArchitectureContractAssert`.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон: **159 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 670/670 · 308/308. Roslyn: 0 комментариев в 63 `.cs`-файлах; токены и директивы сохранены.

`StorageSessionTransferTests` проверяет живую ссылку после восстановления в новом Scope, отказ для извлечённой и посторонней ссылок, отказ для зависимости между записями FIFO, отсоединение и восстановление свойства без ссылки.

`FailedCutoverPermanentlyAbortsEvenAnEscapedDestination` проверяет отказ второго элемента хвоста и исключение из callback после подготовки: полная FIFO остаётся у источника, а отменённое назначение не выполняет команды ни через очередь, ни через сохранённую ссылку.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** чтение, запись и удаление разделены; профиль и кодеки — точки OCP/DIP; доменные команды не разрешают ключи. При извлечении запись исключается из реестра. При сохранении сессия сверяет ссылки свойств и ссылки, разрешённые кодеками команд через `Storage.CommandLink`, с фактической FIFO; сверяется также идентичность экземпляра. Несовпадение даёт `InvalidOperationException` до выдачи JSON. Для свойства `DetachCommandLink` записывает маркер `StorageDetachedCommandReference`, который кодек сохраняет как `null`. Зависимую ожидающую команду нужно выполнить до снятия снимка. Доверенные кодеки команд обязаны разрешать все хранимые ссылки через `Storage.CommandLink` при декодировании; непрозрачные произвольные GUID не считаются ссылками.

- **Зачем сначала создать все ссылки?** Иначе нельзя сослаться на более позднюю запись FIFO при декодировании свойства или команды.
- **Сериализуется ли Scope?** Нет, профиль пересоздаёт runtime-поля внутри целевого контекста.
- **Когда перестаёт исполняться источник?** Исполнение приостановлено на время Transfer, окончательное закрытие — после успешной передачи хвоста.
