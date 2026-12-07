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

**Tests**

- `Tests/Collisions/CheckCollisionsCommandTests.cs`
- `Tests/Collisions/CollisionDataGenerationTests.cs`
- `Tests/Collisions/CollisionDimensionTests.cs`
- `Tests/Collisions/CollisionFileCommandsTests.cs`
- `Tests/Collisions/CollisionIndexPipelineTests.cs`
- `Tests/Collisions/CollisionsArchitectureTests.cs`
- `Tests/Collisions/CollisionsTreeTests.cs`

## 3. Поток выполнения, IoC и Scope

. `CreateCollisionInfoCommand` генерирует допустимые относительные состояния на дискретной траектории.
. `BuildCollisionIndexCommand` строит индекс; `CollisionTree` хранит состояния в `HashSet<CollisionState>`.
. `CheckCollisionsCommand` для кандидатов ищет индекс по паре форм и относительное состояние. Старый 2D-файловый путь отдельный.

Собственных ключей IoC нет: хост предоставляет команды, контексты, набор кандидатов и хранилище индексов для данной игры; `Scope` сам пространственный поиск не создаёт.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон **до docs-прохода**: `64c6525`, **109 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 370/370 · 190/190. Повторный запуск не выполнялся.

Проверены 3D/4D генерация → индекс → запрос, несовместимые размерности, крайние скорости, попадание/промах, чтение и запись legacy-файла.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** генерация, I/O, индекс и запрос разделены; узкие интерфейсы, без конкретных сущностей и `Resolve` в командах. **Пробел:** `Core/Collisions/CheckCollisionsCommand.cs:24` перебирает `Others`; `CollisionTree` индексирует состояния, не соседей мира. Если хост передаст весь мир для каждой цели, пары остаются квадратичными. Для исполнения запрета полного перебора нужен внешний broad phase (сетка/разбиение), а не оговорка о `HashSet`.

- **Дерево ли CollisionTree?** Нет, это историческое имя индекса равенства состояний.
- **Где оптимизирован поиск?** Быстрый запрос уже вычисленного состояния и расчёт интервала тиков, не отбор соседей.
- **Какая размерность у относительного состояния?** Размерности координат и скоростей должны совпадать; разности считаются в `long`.
