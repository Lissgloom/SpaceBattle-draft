# auth

## 1. Назначение
Проверка и изменение прав, не аутентификация клиента.

## 2. Добавленные файлы
- Core/Authorization/AddPermissionCommand.cs
- Core/Authorization/AuthTreeRepository.cs
- Core/Authorization/CheckPermissionCommand.cs
- Core/Authorization/IAuthRepository.cs
- Core/Authorization/IAuthenticatedPrincipal.cs
- Core/Authorization/IPermissionAddContext.cs
- Core/Authorization/IPermissionAddRepository.cs
- Core/Authorization/IPermissionCheckContext.cs
- Core/Authorization/IPermissionCheckRepository.cs
- Core/Authorization/IPermissionRemoveContext.cs
- Core/Authorization/IPermissionRemoveRepository.cs
- Core/Authorization/RegisterAuthDependenciesCommand.cs
- Core/Authorization/RemovePermissionCommand.cs
- Tests/Authorization/AuthArchitectureTests.cs
- Tests/Authorization/AuthCommandsTests.cs
- Tests/Authorization/AuthConcurrencyTests.cs
- Tests/Authorization/AuthCoverageBoundaryTests.cs
- Tests/Authorization/AuthTestContext.cs
- Tests/Authorization/AuthTreeRepositoryTests.cs
- Tests/Authorization/RegisterAuthDependenciesCommandTests.cs
- docs/auth.md

## 3. Публичные типы модуля
AddPermissionCommand, AuthTreeRepository, CheckPermissionCommand, IAuthRepository, IPermissionAddContext, IPermissionAddRepository, IPermissionCheckContext, IPermissionCheckRepository, IPermissionRemoveContext, IPermissionRemoveRepository, RegisterAuthDependenciesCommand, RemovePermissionCommand.

## 4. Выполнение и решения аудита
`CheckPermissionCommand` читает идентификатор субъекта из `IAuthenticatedPrincipal`, полученного адаптером от доверенного хоста после аутентификации. Не связывайте этот контракт с клиентским полем ID. Помещайте проверку перед защищённым действием в исполняемую игровым актором макрокоманду. Проверка отдельна от аудита и администрирования прав.

`AuthTreeRepository` глубоко копирует исходное дерево и сериализует чтение и изменения на одном экземпляре. Регистрируйте новый репозиторий в каждом игровом `Scope`: наследование родительской регистрации само по себе не изолирует права. Изменение прав доступно только доверенному слою сборки приложения.

## 5. IoC и Scope
Статический IoC из dev, без IIoc. Scopes.New/Current/Current.Set и иерархия родителей
определяют контекст разрешения, а не транзакции, синхронизацию или автоматический lifetime.
IoC-тесты используют IocFixture: независимый корень, восстановление прежнего Scope.
ThreadLocal не распространяется через await. Общая инфраструктурная readonly ThreadLocal-ссылка
разрешена; общего mutable Singleton-реестра игры нет.
Литералы ключей и зависимостей в исходниках:
- `Adapters.IPermissionAddContext`
- `Adapters.IPermissionCheckContext`
- `Adapters.IPermissionRemoveContext`
- `Authorization.Add`
- `Authorization.Check`
- `Authorization.Remove`
- `Authorization.Repository`
- `IoC.Register`

## 6. Проверки
07.12.2026: Release -warnaserror, 0 ошибок/предупреждений;
xUnit --no-build с XPlat Code Coverage. Тесты; строки; ветви: 93; 314/314; 140/140.
`AuthorizedCommandDecorator` реализует `ICommand` и проверяет ACL через `CheckPermissionCommand` перед каждым вызовом внутренней команды. Хост передаёт контекст с доверенным `IAuthenticatedPrincipal` и метаданными действия; клиентский payload не является источником principal. При отказе выбрасывается `UnauthorizedAccessException`, внутренняя команда не вызывается.
Проверены конкурентные изменения ACL, изоляция соседних игровых Scope и отказ без доверенного принципала.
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
