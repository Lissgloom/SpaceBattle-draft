# auto-adapter: устройство модуля и архитектурный аудит

Проверено 23 ноября 2026 года по локальному исходному коммиту `548732c077ffe07a9cdd9d5d077987188e191f1d`.
Сверка с `dev`: все файлы кроме этого документа имеют статус **A**, база не изменена.
Это независимая ветка, не доказательство совместной сборки всех 13 модулей.
Пути ниже — от корня репозитория `C:\Users\Lissy\Desktop\ООАиП черновик\SpaceBattle-draft`.

## 1. Суть модуля (простыми словами)

Создание адаптеров узких интерфейсов во время выполнения и автоматическая регистрация подходящих команд по отражению.

## 2. Файлы и ключевые сущности

Полный перечень добавленных C#-файлов относительно dev (базовые Core/Tests не дублируются в списке):

- `Core/Adapters/CommandRegistrationDescriptor.cs` — `CommandRegistrationDescriptor`.
- `Core/Adapters/DynamicAdapterFactory.cs` — `DynamicAdapterFactory`.
- `Core/Adapters/IAdapterFactory.cs` — `IAdapterFactory`.
- `Core/Adapters/IMoving.cs` — `IMoving`.
- `Core/Adapters/IRotating.cs` — `IRotating`.
- `Core/Adapters/IoCAdapterProxy.cs` — `IoCAdapterProxy`.
- `Core/Adapters/MoveCommand.cs` — `MoveCommand`.
- `Core/Adapters/RegisterIoCDependencyAutoAdapterCommand.cs` — `RegisterIoCDependencyAutoAdapterCommand`.
- `Core/Adapters/RotateCommand.cs` — `RotateCommand`.
- `Tests/Adapters/AdapterBoundaryTests.cs` — `AdapterBoundaryTests`, `IEvents`, `ProxyProbe`.
- `Tests/Adapters/ArchitectureContractTests.cs` — `ArchitectureContractTests`.
- `Tests/Adapters/DynamicAdapterFactoryTests.cs` — `ITestUnsupportedMethodAdapter`, `DynamicAdapterFactoryTests`, `ActionCommand`.
- `Tests/Adapters/RegisterIoCDependencyAutoAdapterCommandTests.cs` — `RegisterIoCDependencyAutoAdapterCommandTests`, `DelegateCommand`.

Общее из dev: ICommand/IGameItem/IIoc, GameItem, экземплярный Ioc, Scope,
InSeparateScopeCommand, MacroCommand и математические примитивы в Core/Primitives.
База тоже прочитана при аудите; её исходники одинаковы во всех проверенных ветках.

## 3. Как работает (поток выполнения)

RegisterIoCDependencyAutoAdapterCommand.DiscoverCommands ищет public ICommand с суффиксом Command, одним интерфейсом в единственном конструкторе; исключает IIoc, generic-интерфейсы и обычные методы. CommandRegistrationDescriptor компилирует фабрики. Ключи: Adapter.<Interface.FullName>Adapter и Commands.<Command.FullName>. DynamicAdapterFactory создаёт DispatchProxy. IoCAdapterProxy.Invoke направляет getter в Properties.<Name>, setter — в Properties.<Name>.Set с последующим Execute. Стратегии Properties регистрируются снаружи.

Регистрации выполняет внешний композиционный корень в нужном Scope. Ioc хранит
ThreadLocal<Scope> в поле экземпляра. Scope наследует регистрации родителя, но не
превращает возвращаемые объекты в scoped-single-instance автоматически: время жизни
задаёт сама стратегия. InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
ThreadLocal не переносит игровой Scope через await и не блокирует общие объекты.

## 4. Тесты и проверки

DynamicAdapterFactoryTests проверяет getter/setter end-to-end, отсутствие стратегии, null и неподдерживаемый метод. AdapterBoundaryTests — concrete type, лишние аргументы, неверный setter и события. RegisterIoCDependencyAutoAdapterCommandTests — обнаружение, фильтрацию и скомпилированную фабрику Rotate.

### Навигация по тестам

- `Tests/Adapters/AdapterBoundaryTests.cs`: `FactoryRejectsConcreteClassType`, `RequireItemRejectsWrongTypeAndExtraArguments`, `ProxyRejectsMissingMethodMalformedSetterAndEvents`.
- `Tests/Adapters/ArchitectureContractTests.cs`: `MoveCommandHasOneInterfaceConstructorAndRejectsNull`, `RotateCommandHasOneInterfaceConstructorAndRejectsNull`, `ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities`.
- `Tests/Adapters/DynamicAdapterFactoryTests.cs`: `Create_ThrowsArgumentNullException_WhenItemIsNull`, `Adapter_DelegatesGetterAndSetter_ToIoCPropertyStrategies`, `Adapter_PropagatesIoCException_WhenPropertyStrategyMissing`, `Adapter_ThrowsNotSupportedException_WhenNonPropertyMethodInvoked`, `Execute`.
- `Tests/Adapters/RegisterIoCDependencyAutoAdapterCommandTests.cs`: `Constructor_ThrowsArgumentNullException_WhenAssembliesIsNull`, `DiscoverCommands_FindsOnlyEligibleCommandsWithSingleInterfaceConstructor`, `Execute_RegistersCompiledAdapterAndCommandStrategies_EndToEnd`, `RegisteredAdapterStrategy_Throws_WhenItemArgumentMissing`, `Execute`.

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
**72/72**, не выполнено: 0.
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

MoveCommand/RotateCommand соблюдают игровой контракт. Resolve в proxy — разрешённая адаптерная инфраструктура; статический конструктор DynamicAdapterFactory лишь проверяет T, mutable static отсутствует. Есть интеграционные дубли IMoving/MoveCommand и IRotating/RotateCommand в Core/Adapters вместо Core/Movement и Core/Rotation (не дубли базы dev, но блокер общего compile при слепом объединении). Автоключи НЕ совпадают с Adapters.IMoving/IRotating и Commands.Move/Rotate других веток: нужны новые alias-регистрации. Proxy использует текущий Scope в момент доступа, а не захватывает Scope создания. Нужны динамический код/выражения, NativeAOT не заявлен. Индексаторы и события не являются полноценно поддерживаемыми свойствами. DiscoverCommands может пропустить интерфейсы с методами (например IGameLoop).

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
