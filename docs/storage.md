# storage

## 1. Назначение
Хранение IGameItem по ID.

## 2. Добавленные файлы
- Core/Storage/CreateGameEntityCommand.cs
- Core/Storage/DeleteGameEntityCommand.cs
- Core/Storage/IGameEntityCreate.cs
- Core/Storage/IGameEntityDelete.cs
- Core/Storage/IGameEntityReader.cs
- Core/Storage/IGameEntityRemover.cs
- Core/Storage/IGameEntityWriter.cs
- Core/Storage/IGameRepository.cs
- Core/Storage/InMemoryGameRepository.cs
- Core/Storage/RegisterStorageDependenciesCommand.cs
- Tests/Storage/CreateGameEntityCommandTests.cs
- Tests/Storage/DeleteGameEntityCommandTests.cs
- Tests/Storage/InMemoryGameRepositoryTests.cs
- Tests/Storage/StorageArchitectureTests.cs
- Tests/Storage/StorageLifetimeTests.cs
- Tests/Storage/StorageRegistrationTests.cs
- docs/storage.md

## 3. Публичные типы модуля
CreateGameEntityCommand, DeleteGameEntityCommand, IGameEntityCreate, IGameEntityDelete, IGameEntityReader, IGameEntityRemover, IGameEntityWriter, IGameRepository, InMemoryGameRepository, RegisterStorageDependenciesCommand.

## 4. Выполнение и решения аудита
Reader/Writer/Remover разделены. ConcurrentDictionary защищает индекс, не свойства IGameItem. Регистратор вызывает Game.Repository.Factory один раз и сохраняет экземпляр в Scope. Регистрировать внутри каждой игры. Collision-код полностью удалён. Create: валидация, Save, публикация ID; падающий setter ID не откатывает Save.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Adapters.GameEntityCreate`
- `Adapters.GameEntityDelete`
- `Game.Entity.Add`
- `Game.Entity.Get`
- `Game.Entity.Remove`
- `Game.Repository`
- `Game.Repository.Factory`
- `IoC.Register`

## 6. Проверки
23.11.2026: dotnet restore; Release -warnaserror --no-restore, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 74; 178/178; 86/86.
Пропусков нет. Это фактические числители/знаменатели SpaceBattle.Lib, без исключения классов.
Coverage/TestResults удаляются сразу после чтения XML. CI/PR не запускались.
Точный набор сценариев находится в перечисленных тестах: нормальное выполнение,
невалидные входы, ошибки зависимостей и добавленные граничные/конкурентные случаи.

## 7. Отче наш и будущая стыковка
Игровые команды: один узкий интерфейс, null guard, void Execute, без прямого Resolve.
Регистрации/адаптеры/фабрики/scope-команды — отдельная инфраструктура.
Конкретных игровых сущностей нет. Общие контракты берутся из dev; тестовые классы
имеют уникальные имена, конфликтующий ArchitectureContractTests удалён.
Diff относительно dev строго Added. Общие файлы и CI не меняются в feature.
MacroCommand не откатывает изменения; падающие setter/внешние эффекты требуют отдельного
атомарного backend. Зелёная изолированная ветка не доказывает совместимость всех runtime-регистраций.
