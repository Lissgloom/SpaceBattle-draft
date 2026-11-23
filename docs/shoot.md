# shoot

## 1. Назначение
Инициализация выстрела через IShootable.

## 2. Добавленные файлы
- Core/Shooting/FireCommand.cs
- Core/Shooting/IShootable.cs
- Core/Shooting/IWeaponized.cs
- Tests/Shooting/FireCommandTests.cs
- Tests/Shooting/ShootArchitectureTests.cs
- Tests/Shooting/ShootBoundaryTests.cs
- docs/shoot.md

## 3. Публичные типы модуля
FireCommand, IShootable, IWeaponized.

## 4. Выполнение и решения аудита
FireCommand читает все входы, проверяет null и размерности, затем вызывает один IWeaponized.Initialize. Три setter удалены. Атомарный backend инициализатора предоставляет интеграция; при невалидных входах он не вызывается. Собственных ключей IoC нет.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- Собственных строковых IoC-регистраций нет.

## 6. Проверки
23.11.2026: dotnet restore; Release -warnaserror --no-restore, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 68; 159/159; 86/86.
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
