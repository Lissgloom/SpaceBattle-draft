# move

## 1. Назначение
Перемещение через IMoving.Position + Velocity.

## 2. Добавленные файлы
- Core/Movement/MoveCommand.cs
- Core/Movement/RegisterIoCDependencyMacroMoveRotateCommand.cs
- Core/Movement/RegisterIoCDependencyMoveCommand.cs
- Tests/Movement/MoveArchitectureTests.cs
- Tests/Movement/MoveBoundaryTests.cs
- Tests/Movement/MoveCommandTests.cs
- Tests/Movement/RegisterIoCDependencyMacroMoveRotateCommandTests.cs
- Tests/Movement/RegisterIoCDependencyMoveCommandTests.cs
- docs/move.md

## 3. Публичные типы модуля
MoveCommand, RegisterIoCDependencyMacroMoveRotateCommand, RegisterIoCDependencyMoveCommand.

## 4. Выполнение и решения аудита
IMoving взят из dev. Разная размерность, null или переполнение int дают отказ до вызова сеттера позиции. Macro.Move/Rotate собираются из Specs.Move/Rotate через Commands.Macro.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Adapters.IMoving`
- `Commands.Move`
- `IoC.Register`
- `Macro.Move`
- `Macro.Rotate`
- `Specs.Move`
- `Specs.Rotate`

## 6. Проверки
07.12.2026: dotnet restore; Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 81; 182/182; 98/98.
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
