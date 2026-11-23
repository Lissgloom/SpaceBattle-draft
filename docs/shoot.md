# shoot: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `853d99719e40a2c3b92e5911eab8e2903882a6e1`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

Инициализация заранее предоставленного снаряда значениями стрелявшего объекта. Команда ничего не создаёт и не знает конкретных игровых классов.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Shooting/FireCommand.cs` — `FireCommand`.
- `Core/Shooting/IShootable.cs` — `IShootable`.
- `Core/Shooting/IWeaponized.cs` — `IWeaponized`.
- `Tests/Shooting/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Shooting/FireCommandTests.cs` — `FireCommandTests`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

Композиционный корень передаёт FireCommand один IShootable. Execute сначала читает Position, Velocity, Direction и Projectile, затем последовательно записывает свойства IWeaponized. Ветка не содержит IoC-регистрации FireCommand: адаптер и фабрика остаются задачей сборки.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

FireCommandTests проверяет копирование всех свойств, null, ошибки каждого getter, отказ получения Projectile и первого setter. Тесты используют локальные Moq без контейнера, поэтому отдельный Scope им не нужен.

### Навигация по тестам

- `Tests/Shooting/ArchitectureContractTests.cs`: `FireCommandHasOneInterfaceConstructorAndRejectsNull`, `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
- `Tests/Shooting/FireCommandTests.cs`: `Constructor_ShouldThrow_WhenShootableIsNull`, `Execute_ShouldInitializeProjectileWithShooterParams`, `Execute_ShouldThrowAndNotMutateProjectile_WhenPositionCannotBeRead`, `Execute_ShouldThrowAndNotMutateProjectile_WhenVelocityCannotBeRead`, `Execute_ShouldThrowAndNotMutateProjectile_WhenDirectionCannotBeRead`, `Execute_ShouldThrow_WhenProjectileCannotBeRead`, `Execute_ShouldThrow_WhenProjectilePropertyCannotBeSet`.

IoC-тесты владеют экземпляром IocFixture (контейнер и дочерний Scope на экземпляр теста,
Dispose восстанавливает Scope и освобождает контейнер). Остальные тесты используют
локальные объекты/Moq и не нуждаются в искусственном Scope. Статические helpers создают
локальные данные, общих изменяемых тестовых полей не обнаружено. Зависимостей исходников
Tests от .git/coverage-six, жёстких пользовательских путей и порядка запуска не найдено.

Выполнено из корня репозитория:

```shell
dotnet build SpaceBattle.sln -c Release -warnaserror
dotnet test Tests/SpaceBattle.Tests.csproj -c Release --no-build
```

Локально Windows, SDK 10.0.300: сборка без предупреждений/ошибок; тесты
**67/67**, не выполнено: 0.
TRX и логи находятся локально в .git/architecture-audit, в коммит не включены.
Coverage заново не измерялся. CI/PR и Linux-runner в этом аудите не проверялись.

## 5. Проверка по «Отче наш» и нюансы

### Проверенные инварианты

- **OCP:** git diff --name-status dev даёт только A вне этого документа; Core/Tests/CI
  базы не изменены, старых копий базовых типов по альтернативным путям внутри ветки нет.
  Повторы типов МЕЖДУ независимыми ветками перечислены ниже и требуют отдельной интеграции.
- **SRP/ISP/DIP:** нет конкретных игровых классов Ship/Asteroid/Bullet/Bag/Backpack;
  команды используют роли. Предметные строки в тестах — примеры данных, не классы.
  Конкретные инфраструктурные зависимости и спорные границы интерфейсов отмечены ниже.
- **Состояние:** нет Singleton, static ServiceLocator, пользовательских mutable static
  словарей/счётчиков. Чистые static-методы, const и неизменяемые примитивы допустимы.
  Архитектурный reflection-тест фильтрует compiler-generated types и не является
  полноценным доказательством: выполнен и ручной просмотр исходников.
- **Команды:** игровые команды имеют суффикс Command, реализуют void Execute(),
  принимают один интерфейс с проверкой null и не вызывают Resolve напрямую в Execute.
  Базовые ActionCommand/EmptyCommand/MacroCommand — инфраструктура композиции;
  регистраторы, фабрики, адаптеры, scope-обёртки и тестовые helpers — не игровые команды.
  Разрешённый Resolve в адаптере не делает игровую команду service locator.
- **Изоляция:** собственный контейнер/Scope либо локальные объекты; нет общих локальных
  файлов и глобального состояния. Пройденные тесты не доказывают транзакционность и
  конкурентную безопасность или отсутствие всех возможных межмодульных конфликтов.

### Конкретные замечания и условия стыковки

Основные инварианты соблюдены. IShootable/IWeaponized — роли, не конкретные сущности. FireCommand.Execute не атомарен: отказ Velocity/Direction setter оставит ранее записанные свойства. Execute_ShouldThrow_WhenProjectilePropertyCannotBeSet проверяет только отказ первого setter. Создание и помещение снаряда в repository/очередь не реализованы этой веткой.

Замечания зафиксированы, но исходники намеренно не исправлялись: этот этап меняет только
документ. Независимые build/test не заменяют интеграционные тесты общего namespace,
IoC-ключей, времени жизни объектов и отказов между несколькими изменениями состояния.

### ????? ?????? ?????????????? ?????? ??????

?? ???? 13 ?????? ???? Tests/<??????>/ArchitectureContractTests.cs ?????????
???? ? ??? ?? SpaceBattle.Tests.ArchitectureContractTests. ? fuel/combat/game-builder
????? ??????????? SpaceBattle.Tests.ConstructorTests; ? storage/collisions/auth ?
CollisionTreeTests (? storage ???? Tests/Storage/CollisionTreeCoverageTests.cs).
?????? ????? ?? ??????? namespace. ??? ?????????? ????????? ?????? ????? ?????????
?????????? ????? ? ???????; ??????? ????????????? ????? ????? ?? ????????. ???????
(????? ????? ????? ????? ??????????, ?????????? ?????/namespace ?????? ???? ?????
?????????? ?????????? ? ????????? ?????????????? ???????) ??????????? ??? ???????
??????, ? ?? ??????? ???????????? ????? ? ???? ??????. ??????????? ?? ???? ?????
????? ????????????, ?? ?????????? ??????????? ?????? ???????????? ??? diff.
