# auto-adapter

## 1. Назначение
Генерация property-адаптеров DispatchProxy и expression-стратегий.

## 2. Добавленные файлы
- Core/Adapters/CommandRegistrationDescriptor.cs
- Core/Adapters/DynamicAdapterFactory.cs
- Core/Adapters/IAdapterFactory.cs
- Core/Adapters/IoCAdapterProxy.cs
- Core/Adapters/RegisterIoCDependencyAutoAdapterCommand.cs
- Tests/Adapters/AdapterBoundaryTests.cs
- Tests/Adapters/AdapterScopeTests.cs
- Tests/Adapters/AdapterTestCommands.cs
- Tests/Adapters/DynamicAdapterFactoryTests.cs
- Tests/Adapters/RegisterIoCDependencyAutoAdapterCommandTests.cs
- docs/auto-adapter.md

## 3. Публичные типы модуля
CommandRegistrationDescriptor, DynamicAdapterFactory, IAdapterFactory, IoCAdapterProxy, RegisterIoCDependencyAutoAdapterCommand.

## 4. Выполнение и решения аудита
Дубли MoveCommand/RotateCommand/IMoving/IRotating удалены. Тестовые команды имеют уникальные имена AdapterTest*. Ключи Adapters.<InterfaceName>, Commands.<Name без Command>. Proxy использует текущий Scope при доступе, не Scope создания. Properties.<Name> и Properties.<Name>.Set. Выбирать явную или авто-регистрацию, контролировать сканируемые сборки.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Adapters.`
- `Commands.`
- `IoC.Register`
- `Properties.`

## 6. Проверки
23.11.2026: dotnet restore; Release -warnaserror --no-restore, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 67; 179/179; 116/116.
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
