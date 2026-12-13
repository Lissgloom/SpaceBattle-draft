# auth

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, раздел «Команды», `12) 04.12.md` и `Диктофон 04.12.md` §3: отдельная проверка прав и декорирование по `ICommand`, без условий ACL в предметных классах.

## 2. Состав модуля

**Core**

- `Core/Authorization/AddPermissionCommand.cs`
- `Core/Authorization/AuthPolicySnapshot.cs`
- `Core/Authorization/AuthTreeRepository.cs`
- `Core/Authorization/AuthorizedCommandDecorator.cs`
- `Core/Authorization/CheckPermissionCommand.cs`
- `Core/Authorization/IAuthRepository.cs`
- `Core/Authorization/IAuthenticatedPrincipal.cs`
- `Core/Authorization/IPermissionAddContext.cs`
- `Core/Authorization/IPermissionAddRepository.cs`
- `Core/Authorization/IPermissionCheckContext.cs`
- `Core/Authorization/IPermissionCheckRepository.cs`
- `Core/Authorization/IPermissionRemoveContext.cs`
- `Core/Authorization/IPermissionRemoveRepository.cs`
- `Core/Authorization/RegisterAuthDependenciesCommand.cs`
- `Core/Authorization/RemovePermissionCommand.cs`

**Tests**

- `Tests/Authorization/AuthArchitectureTests.cs`
- `Tests/Authorization/AuthCommandsTests.cs`
- `Tests/Authorization/AuthConcurrencyTests.cs`
- `Tests/Authorization/AuthCoverageBoundaryTests.cs`
- `Tests/Authorization/AuthTestContext.cs`
- `Tests/Authorization/AuthTreeRepositoryTests.cs`
- `Tests/Authorization/RegisterAuthDependenciesCommandTests.cs`

## 3. Поток выполнения, IoC и Scope

1. Хост поставляет доверенный `IAuthenticatedPrincipal`, ID цели, действие и ACL.
2. `AuthorizedCommandDecorator` выполняет `CheckPermissionCommand`; при отказе выбрасывается `UnauthorizedAccessException`, внутренняя команда не вызывается.
3. При разрешении делегирует один вызов; управление разрешениями — отдельные команды и репозиторий.

`Authorization.Repository`, `Authorization.Check`, `Authorization.Add`, `Authorization.Remove` публикуются одним пакетом. Репозиторий разрешается без аргументов, команды требуют три непустые строки (субъект, цель, действие) до обращения к `Adapters.IPermissionCheckContext`, `Adapters.IPermissionAddContext` или `Adapters.IPermissionRemoveContext`. Декоратор собирается хостом, не отдельным ключом. Свой экземпляр ACL нужно зарегистрировать в каждом игровом Scope.

## 4. Тесты и проверенные сценарии

Исторический Release-снимок `64ee09963dba5fc75b71d968736239a9c5c239a0` (см. прежний аудит README): **124 тестов**, без падений и пропусков; `-warnaserror` 0/0; `SpaceBattle.Lib` Line 492/492, Branch 238/238. Этот docs-only коммит не включает новый прогон.

`AuthTreeRepository.CreateSnapshot()` копирует права и `PolicyVersion` под одной блокировкой. `AuthPolicySnapshot` реализует `IPermissionCheckRepository`: хост передаёт его в контекст существующего декоратора на тик. Версия увеличивается только при изменении прав. Конкурентный отзыв не ждёт завершения команды; старый снимок стабилен, новый отклоняет отозванное право.

Проверены доверенный субъект и отсутствие principal, allow/deny и порядок делегирования, null, независимость соседних Scope, параллельные операции ACL и очистка пустых ветвей.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** роли чтения/изменения разделены; ACL не встроен в игровые команды; обёртка сохраняет `ICommand`, но имеет документированный отказ. **Граница:** `Core/Authorization/AuthorizedCommandDecorator.cs:17–18` не блокирует отзыв прав между проверкой и эффектом; нужен хостовый контракт последовательного исполнения при более строгих гарантиях. Аутентификация и автоматическая сборка сетевого маршрута не реализованы.

- **Чей subject проверяется?** Доверенного principal из контекста, а не поля JSON.
- **Почему это декоратор?** Он сам `ICommand`, управляет допуском и делегирует внутренней команде без её изменения.
- **Разные Scope автоматически означают разные ACL?** Нет, унаследованная регистрация вернёт тот же экземпляр.

Для изоляции ACL хост регистрирует свой `AuthTreeRepository` в каждом игровом Scope; унаследованный экземпляр иначе общий. Чтобы исключить TOCTOU, проверка и выполнение должны делить транзакционный контекст, который охватывает версию прав (см. [ADR-005](../ADR.md#adr-005)), либо общую с изменением прав блокировку.
