# rotate

## 1. Назначение
Поворот через IRotating из dev.

## 2. Добавленные файлы
- Core/Rotation/RegisterIoCDependencyRotateCommand.cs
- Core/Rotation/RotateCommand.cs
- Tests/Rotation/RegisterIoCDependencyRotateCommandTests.cs
- Tests/Rotation/RotateArchitectureTests.cs
- Tests/Rotation/RotateBoundaryTests.cs
- Tests/Rotation/RotateCommandTests.cs
- docs/rotate.md

## 3. Публичные типы модуля
RegisterIoCDependencyRotateCommand, RotateCommand.

## 4. Выполнение и решения аудита
Разные знаменатели и null дают отказ до записи Angle. Ключи Commands.Rotate и Adapters.IRotating.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Adapters.IRotating`
- `Commands.Rotate`
- `IoC.Register`

## 6. Проверки
23.11.2026: dotnet restore; Release -warnaserror --no-restore, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 66; 163/163; 88/88.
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
