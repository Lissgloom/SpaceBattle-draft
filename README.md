# SpaceBattle-draft
Учебное ядро игрового сервера: C#, .NET 10, xUnit и Moq. Это библиотека движка и серверных протоколов, не готовый исполняемый сервер.

## Пять столпов
1. Универсальный IGameItem и узкие интерфейсы вместо конкретных сущностей.
2. Экземплярный IoC, иерархические Scope и ThreadLocal для изоляции.
3. Игровые команды принимают один узкий интерфейс, не обращаются к IoC.
4. Стратегии свойств и фабрики адаптеров отделены от бизнес-логики.
5. Композиция через MacroCommand и string[] конфигурацию; SOLID и независимые тесты.

## Проверка
Из корня репозитория:
```shell
dotnet restore SpaceBattle.sln
dotnet build SpaceBattle.sln --configuration Release --no-restore
dotnet test Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage"
```

## Ветки
`dev` — замороженная база, включая общие математические примитивы. Все feature-ветки независимы и основаны непосредственно на dev; автоматического объединения нет.
- `rotate`
- `move`
- `fuel`
- `shoot`
- `combat`
- `start-stop`
- `storage`
- `collisions`
- `gameloop`
- `auto-adapter`
- `game-builder`
- `server-messaging`
- `auth`

Экземпляр IIoc передаётся инфраструктуре явно. В тестах IocFixture владеет контейнером; внешнего пакета App/Hwdtech нет. Инфраструктурные регистрации, фабрики и переключение Scope — не игровые команды, поэтому их конструкторы могут принимать несколько зависимостей.
