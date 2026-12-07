# combat

## 1. Назначение
Урон, отключение и определение победителя.

## 2. Добавленные файлы
- Core/Combat/ApplyDamageCommand.cs
- Core/Combat/CheckGameOverCommand.cs
- Core/Combat/DisableEntityCommand.cs
- Core/Combat/IDamageApplicable.cs
- Core/Combat/IEntityDisableContext.cs
- Core/Combat/IGameOverCheckable.cs
- Core/Combat/RegisterIoCDependencyCombatCommand.cs
- Tests/Combat/CombatArchitectureTests.cs
- Tests/Combat/CombatBoundaryTests.cs
- Tests/Combat/CombatConstructorTests.cs
- Tests/Combat/CombatTests.cs
- docs/combat.md

## 3. Публичные типы модуля
ApplyDamageCommand, CheckGameOverCommand, DisableEntityCommand, IDamageApplicable, IEntityDisableContext, IGameOverCheckable, RegisterIoCDependencyCombatCommand.

## 4. Выполнение и решения аудита
IDamageApplicable и IEntityDisableContext разделяют Health/Damage и Health/IsActive; IGameOverCheckable видит только команды/результат. Широкий IDamageable удалён. Отрицательные значения запрещены до setter.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Adapters.IDamageApplicable`
- `Adapters.IEntityDisableContext`
- `Adapters.IGameOverCheckable`
- `Commands.ApplyDamage`
- `Commands.CheckGameOver`
- `Commands.DisableEntity`
- `IoC.Register`

## 6. Проверки
07.12.2026: Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 90; 242/242; 142/142.
Проверка окончания игры валидирует весь список команд-участниц и публикует один неизменяемый `GameOverResult`. Список операций проверяет `MacroCommand` из родительской ветки до применения урона.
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
