# SpaceBattle-draft
Учебная библиотека C# / .NET 10 / xUnit / Moq, курс ООАиП.

## Архитектура курса
Статический SpaceBattle.Lib.IoC.Resolve<T>(string, params object[]) соответствует
вызовам конспектов «С пар». Там нет готовой реализации Hwdtech и тестового проекта;
используется собственная реализация без нового пакета. Лишний IIoc удалён.
Ключи: IoC.Register, Scopes.New, Scopes.Current, Scopes.Current.Set.
Scopes.New по умолчанию наследует текущий Scope; new Scope() создаёт независимый корень.

Текущий Scope хранится в инфраструктурном static readonly ThreadLocal<Scope>.
Это изменяемая потоковая ссылка, а не общий реестр игры и не Singleton.
ThreadLocal не переносится автоматически через await. Игровое исполнение синхронно;
InSeparateScopeCommand восстанавливает предыдущий Scope в finally.
Scope задаёт поиск зависимостей, не транзакцию и не синхронизацию игровых данных.
Регистрации в разделяемом Scope согласуются композиционным корнем до выполнения игры.

## Инварианты
IGameItem вместо Ship/Asteroid/Bag и других конкретных игровых сущностей.
Игровая команда: суффикс Command, один узкий интерфейс, null guard, void Execute,
без IoC.Resolve внутри Execute. Регистрации, адаптеры, стратегии и scope-команды — инфраструктура.
MacroCommand прекращает последовательность при ошибке, но не делает автоматический rollback.

## Структура Core
- Abstractions: ICommand, IGameItem, IMoving, IRotating, ICommandContainer, ICommandReceiver.
- Commands: ActionCommand, EmptyCommand, MacroCommand.
- IoC: статический фасад, регистрации, CreateMacroCommandStrategy.
- Scopes: Scope и InSeparateScopeCommand.
- Items: GameItem.
- Primitives: неизменяемые Angle, Point, Vector; координаты N-мерные.
В конспекте IMovingObject.Location; в проекте единое IMoving.Position.
Angle использует long при нормализации и сложении, не переполняется на int-границах.

## Проверка из корня репозитория
```shell
dotnet restore SpaceBattle.sln
dotnet build SpaceBattle.sln --configuration Release -warnaserror --no-restore
dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage
```
База: 54/54 теста; SpaceBattle.Lib — 143/143 строки и 84/84 ветви (100%/100%).
Процент подтверждён XML coverlet без исключения классов. Coverage/TestResults удаляются после замера.
CI сохранён без изменений. Локальная проверка не равна проверке GitHub Actions.

## Фича-модули
rotate, move, fuel, shoot, combat, start-stop, storage, collisions, gameloop,
auto-adapter, game-builder, server-messaging, auth остаются отдельными ветками.
Каждая добавляет свои файлы, не меняя файлы dev; документация docs/<branch>.md находится в соответствующей ветке.
