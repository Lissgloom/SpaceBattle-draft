# collisions

## 1. Назначение и связь с `С пар`

`12) 04.12.md`, раздел о коллизиях, и `Диктофон 04.12.md` §1.3: поиск через специализированные данные, не через дерево сущностей. Пайплайн проверяет относительные состояния в произвольной размерности.

## 2. Состав модуля

**Core**

- `Core/Collisions/BuildCollisionIndexCommand.cs`
- `Core/Collisions/CheckCollisionsCommand.cs`
- `Core/Collisions/CollisionState.cs`
- `Core/Collisions/CollisionTree.cs`
- `Core/Collisions/CreateCollisionInfoCommand.cs`
- `Core/Collisions/CreateCollisionTreeCommand.cs`
- `Core/Collisions/ICollisionCheckable.cs`
- `Core/Collisions/ICollisionFileReadable.cs`
- `Core/Collisions/ICollisionFileWritable.cs`
- `Core/Collisions/ICollisionIndexBuildable.cs`
- `Core/Collisions/ICollisionInfoCreatable.cs`
- `Core/Collisions/ICollisionObject.cs`
- `Core/Collisions/ICollisionStorageEntry.cs`
- `Core/Collisions/ICollisionTreeCreatable.cs`
- `Core/Collisions/ReadCollisionInfoFileCommand.cs`
- `Core/Collisions/WriteCollisionInfoFileCommand.cs`
- `Core/Collisions/SpatialGridIndex.cs` — `SpatialGridIndex`, `ICollisionCandidateProvider`, `ISpatialGridWriter`.
- `Core/Collisions/SpatialCollisionCheckContext.cs` — адаптер и `CollisionsBroadphaseRegistration`.

**Tests**

- `Tests/Collisions/CheckCollisionsCommandTests.cs`
- `Tests/Collisions/CollisionDataGenerationTests.cs`
- `Tests/Collisions/CollisionDimensionTests.cs`
- `Tests/Collisions/CollisionFileCommandsTests.cs`
- `Tests/Collisions/CollisionIndexPipelineTests.cs`
- `Tests/Collisions/CollisionsArchitectureTests.cs`
- `Tests/Collisions/CollisionsTreeTests.cs`
- `Tests/Collisions/SpatialGridTests.cs`

## 3. Поток выполнения, IoC и Scope

1. `CreateCollisionInfoCommand` генерирует допустимые относительные состояния на дискретной траектории.
2. `BuildCollisionIndexCommand` строит индекс; `CollisionTree` хранит состояния в `HashSet<CollisionState>`.
3. `CheckCollisionsCommand` для кандидатов ищет индекс по паре форм и относительное состояние. Старый 2D-файловый путь отдельный.

Хост вызывает `CollisionsBroadphaseRegistration.Create().Execute()` в Scope игры. `Collisions.SpatialGrid.Create` создаёт независимый индекс по размерности и шагу; хост сообщает изменения позиций через `ISpatialGridWriter`. `Collisions.Broadphase.Check` принимает прежний контекст и `ICollisionCandidateProvider`, заменяет выбор `Others` на соседей и возвращает обычный `CheckCollisionsCommand`. Legacy-контекст по-прежнему можно передать напрямую.

Legacy-контекст использует файловое чтение и запись `CollisionInfo` для обратной совместимости с 2D-путём.

## 4. Тесты и проверенные сценарии

Исторический Release-снимок `e0e99ddafd236611e7f577b01f9e7d8ed3f4e552` (см. прежний аудит README): **152 тестов**, без падений и пропусков; `-warnaserror` 0/0; `SpaceBattle.Lib` Line 617/617, Branch 316/316. Этот docs-only коммит не включает новый прогон.

Проверены строгая арность и отказ пакетной регистрации в замороженном Scope, дедупликация и отказ для некорректных кандидатов до публикации результата, удаление последней корзины при переносах и удалении объекта. Legacy-запись материализует вход до открытия файла; сбой перечисления сохраняет исходный файл, но сбой самой записи не транзакционен. Сеткой владеет игровой поток; хост синхронизирует обращения между потоками.

Проверены 3D/4D генерация → индекс → запрос, несовместимые размерности, крайние скорости, попадание/промах, чтение и запись legacy-файла.
`SpatialGridTests` добавляет сквозные 2D/3D проверки с 100 удалёнными объектами, границы соседних ячеек, отрицательные и крайние координаты, обновление и удаление, повторную вставку и невалидные входы.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** `SpatialGridIndex` обходит `(2r+1)^d` ячеек до narrowphase. Для фабрики `Collisions.SpatialGrid.Create` третьим параметром можно передать `searchDistance`: `r = ceil(searchDistance / cellSize)` в `long`. Без параметра `r = 1`, при нуле — только ячейка цели. Отрицательная дистанция и конфигурации с более чем 65 536 ячейками отклоняются при создании. Хост передаёт верхнюю границу расстояния по любой оси и обновляет сетку через `Upsert`. Обратный индекс не сканирует мир при удалении, но в плотной ячейке узкий этап всё ещё может быть квадратичным.

- **Дерево ли CollisionTree?** Нет, это историческое имя индекса равенства состояний.
- **Почему не сканируется весь мир?** Запрос вычисляет соседние ключи, а узкий этап читает только содержимое найденных корзин.
- **Что если дистанция больше шага?** Выбираются несколько колец; тесты 2D/3D находят соседа через две ячейки, не читая повторно координаты 100 дальних объектов.
- **Какая размерность у относительного состояния?** Размерности координат и скоростей должны совпадать; разности считаются в `long`.

[F-P2-04] Publish one immutable collision snapshot.

`SpatialGrid` — вспомогательный индекс вне журнала `TransactionalGameItem`. Хост публикует результат в своей транзакции, если этого требуют правила игры.
