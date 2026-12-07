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

## 3. Поток выполнения, IoC и Scope

. `StorageGameSession` останавливает исполнение на границе команды, снимает сущности и FIFO и делает перенос через callback.
. В целевом Scope профиль конфигурирует кодеки; сессия создаёт ссылки FIFO и пустые сущности, восстанавливает свойства и runtime-поля, затем связывает команды.
. Поздние дескрипторы дописываются в непубликованное назначение; после успеха источник закрывается.

Репозиторий: `Game.Repository`, `Game.Repository.Factory`, `Game.Entity.Add`, `Game.Entity.Get`, `Game.Entity.Remove`, входные `Adapters.GameEntityCreate`, `Adapters.GameEntityDelete`. Профиль предоставляет `Storage.Profiles.<id>`, `Storage.Values.<id>`, `Storage.Commands.<id>`; сессия публикует `Storage.CommandLink` внутри целевого Scope.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон **до docs-прохода**: `6e0639d`, **101 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 401/401 · 156/156. Повторный запуск не выполнялся.

Проверены дубликаты сущностей, откат индекса, FIFO и ошибка восстановления, перенос в новый Scope и общий GUID свойства и другой команды, отказ преждевременного исполнения ссылки.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** чтение, запись и удаление разделены; профиль и кодеки — точки OCP/DIP; доменные команды не разрешают ключи. **Пробел:** `Core/Storage/StorageGameSession.cs:97` удаляет исполненную запись из таблицы ссылок, а `Core/Storage/StorageCommandLink.cs:14–15` пишет её GUID без проверки наличия в FIFO; оставшееся свойство может сделать снимок невосстановимым. До исправления хост обязан очищать такие ссылки. Профили и кодеки доверенные; сетевой протокол и готовые кодеки для произвольного графа макрокоманд не входят в модуль.

- **Зачем сначала создать все ссылки?** Иначе нельзя сослаться на более позднюю запись FIFO при декодировании свойства или команды.
- **Сериализуется ли Scope?** Нет, профиль пересоздаёт runtime-поля внутри целевого контекста.
- **Когда перестаёт исполняться источник?** Исполнение приостановлено на время Transfer, окончательное закрытие — после успешной передачи хвоста.
