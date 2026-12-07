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

. `CreateCollisionInfoCommand` генерирует допустимые относительные состояния на дискретной траектории.
. `BuildCollisionIndexCommand` строит индекс; `CollisionTree` хранит состояния в `HashSet<CollisionState>`.
. `CheckCollisionsCommand` для кандидатов ищет индекс по паре форм и относительное состояние. Старый 2D-файловый путь отдельный.

Хост вызывает `CollisionsBroadphaseRegistration.Create().Execute()` в Scope игры. `Collisions.SpatialGrid.Create` создаёт независимый индекс по размерности и шагу; хост сообщает изменения позиций через `ISpatialGridWriter`. `Collisions.Broadphase.Check` принимает прежний контекст и `ICollisionCandidateProvider`, заменяет выбор `Others` на соседей и возвращает обычный `CheckCollisionsCommand`. Legacy-контекст по-прежнему можно передать напрямую.

## 4. Тесты и проверенные сценарии

Локальный финальный Release-прогон: **117 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 435/435 · 216/216.

Проверены 3D/4D генерация → индекс → запрос, несовместимые размерности, крайние скорости, попадание/промах, чтение и запись legacy-файла.
`SpatialGridTests` добавляет сквозные 2D/3D проверки с 100 удалёнными объектами, границы соседних ячеек, отрицательные и крайние координаты, обновление и удаление, повторную вставку и невалидные входы.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** `SpatialGridIndex` (broadphase) читает только `3^d` локальных ячеек, затем `CheckCollisionsCommand` с `CollisionTree` (narrowphase) проверяет относительное состояние. Обратный индекс и корзины на основе хеш-таблиц не требуют обхода мира при переносе/удалении. Отрицательные координаты делятся с округлением вниз, координаты соседей вычисляются в `long`. Хост владеет сеткой на игровом воркере, публикует перемещения через `Upsert` и выбирает шаг не меньше максимальной проверяемой дистанции по любой оси, иначе возможны пропуски. В плотной ячейке по-прежнему возможен квадратичный узкий этап; число ячеек растёт экспоненциально по размерности.

- **Дерево ли CollisionTree?** Нет, это историческое имя индекса равенства состояний.
- **Почему не сканируется весь мир?** Запрос вычисляет соседние ключи, а узкий этап читает только содержимое найденных корзин.
- **Какая размерность у относительного состояния?** Размерности координат и скоростей должны совпадать; разности считаются в `long`.
