# collisions

## 1. Назначение
N-мерная генерация и проверка коллизий.

## 2. Добавленные файлы
- Core/Collisions/CheckCollisionsCommand.cs
- Core/Collisions/CollisionState.cs
- Core/Collisions/CollisionTree.cs
- Core/Collisions/CreateCollisionInfoCommand.cs
- Core/Collisions/CreateCollisionTreeCommand.cs
- Core/Collisions/ICollisionCheckable.cs
- Core/Collisions/ICollisionFileReadable.cs
- Core/Collisions/ICollisionFileWritable.cs
- Core/Collisions/ICollisionInfoCreatable.cs
- Core/Collisions/ICollisionObject.cs
- Core/Collisions/ICollisionStorageEntry.cs
- Core/Collisions/ICollisionTreeCreatable.cs
- Core/Collisions/ReadCollisionInfoFileCommand.cs
- Core/Collisions/WriteCollisionInfoFileCommand.cs
- Tests/Collisions/CheckCollisionsCommandTests.cs
- Tests/Collisions/CollisionDataGenerationTests.cs
- Tests/Collisions/CollisionDimensionTests.cs
- Tests/Collisions/CollisionFileCommandsTests.cs
- Tests/Collisions/CollisionsArchitectureTests.cs
- Tests/Collisions/CollisionsTreeTests.cs
- docs/collisions.md

## 3. Публичные типы модуля
CheckCollisionsCommand, CollisionState, CollisionTree, CreateCollisionInfoCommand, CreateCollisionTreeCommand, ICollisionCheckable, ICollisionFileReadable, ICollisionFileWritable, ICollisionInfoCreatable, ICollisionObject, ICollisionStorageEntry, ICollisionTreeCreatable, ReadCollisionInfoFileCommand, WriteCollisionInfoFileCommand.

## 4. Выполнение и решения аудита
CollisionState хранит копии N координат long; CollisionTree индексирует все оси. Разности int вычисляются в long. Генерация использует Math.Abs(long), decimal и интервалы дискретных ticks с Round(ToEven), а не миллиарды итераций; скорость генерации ограничена int. int.MinValue безопасен. ICollisionInfoCreatable принимает Candidates и возвращает состояния, без XY-усечения. Legacy Read/Write остаются явно 2D (четыре int), неверное число полей вызывает FormatException. Файловые тесты используют уникальные temp-пути и finally.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- Собственных строковых IoC-регистраций нет.

## 6. Проверки
07.12.2026: Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 109; 370/370; 190/190.
Сценарии 3D и 4D: `CreateCollisionInfoCommand` → `BuildCollisionIndexCommand` → `CheckCollisionsCommand`. Проверка ищет относительное состояние в хеш-индексе для пары форм; `Others` задаёт набор кандидатов для цели, а не все пары мира. Legacy-команды чтения, записи и построения из четырёх `int` остаются отдельным 2D-путём.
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

MidpointRoundedToEvenRejectsCandidateAtIntervalBoundary: tick 2/4, Round(ToEven) переводит 0.5 в 0, не в 1. Закрыты ветви несовпадения координат и matches=false (CreateCollisionInfoCommand, строки 71 и 73). Покрытие 100% / 100%.
