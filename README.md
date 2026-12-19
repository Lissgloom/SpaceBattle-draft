# SpaceBattle-draft

Учебная библиотека игрового сервера и согласования правил: C#, .NET 10, xUnit, Moq. Это модули и тестовые сценарии, а не готовое сетевое приложение. Общая база - `dev`, каждый модуль - отдельная ветка; памятка `docs/<branch>.md` лежит в самой ветке.

## Карта и архитектура

- `Core/Abstractions`, `Core/Items`: узкие интерфейсы и `GameItem` без конкретных типов кораблей или снарядов. `IReadOnlyGameItem` не обязывает клиента поддерживать запись.
- `Core/Primitives`: неизменяемые `Point`, `Vector`, `Angle`; проверка размерности, явное поведение на числовых границах.
- `Core/Commands`: последовательные команды и локальная композиция, в том числе операции с компенсацией.
- `Core/IoC`, `Core/Scopes`: канонический `SpaceBattle.Lib.IoC.Resolve<T>`, `IoC.Register`, `Scopes.New`, `Scopes.Current`, `Scopes.Current.Set`. `Scopes.New` по умолчанию наследует текущий `Scope`, `new Scope()` создаёт независимый корень. `ThreadLocal<Scope>` задаёт текущий контекст потока; `InSeparateScopeCommand` восстанавливает его в `finally`. Контекст не переносится автоматически через `await`.
- `RedirectingScope.Anchor` - общий родитель: опубликованная конфигурация замораживается; `MacroCommand` удерживает одну версию от сборки до конца синхронного исполнения. Независимые `Resolve` могут видеть разные версии. Одиночная и пакетная регистрации выбирают Scope при `Execute`.
- `Tests/`: тесты общей базы и добавления веток; `IocFixture` изолирует текущий контекст.

Пять опор: **SOLID** - узкие роли и зависимости от контрактов; **Command** - единый `void Execute()`; **Adapter** - доступ к свойствам без знания представления; **Factory** - сборка команд отдельно от исполнения; **IoC** - выбор стратегии в нужном `Scope`. `Singleton` запрещён. Инфраструктурная статическая ссылка на `ThreadLocal<Scope>` не является общим экземпляром игры.

## Модули

| Ветка | Назначение | Документация |
|---|---|---|
| `rotate` | Поворот объектов | [docs/rotate.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/rotate/docs/rotate.md) |
| `move` | Движение и изменение скорости | [docs/move.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/move/docs/move.md) |
| `fuel` | Расход топлива и атомарность операций | [docs/fuel.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/fuel/docs/fuel.md) |
| `shoot` | Выстрел и создание снаряда | [docs/shoot.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/shoot/docs/shoot.md) |
| `combat` | Урон, деактивация и исход боя | [docs/combat.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/combat/docs/combat.md) |
| `start-stop` | Запуск и остановка игрового цикла | [docs/start-stop.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/start-stop/docs/start-stop.md) |
| `storage` | Снимки состояния и перенос FIFO | [docs/storage.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/storage/docs/storage.md) |
| `collisions` | Поиск и обработка столкновений | [docs/collisions.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/collisions/docs/collisions.md) |
| `gameloop` | Очереди, кванты и пересылка команд | [docs/gameloop.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/gameloop/docs/gameloop.md) |
| `auto-adapter` | Автоматическое создание адаптеров | [docs/auto-adapter.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/auto-adapter/docs/auto-adapter.md) |
| `game-builder` | Сборка игровой сессии | [docs/game-builder.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/game-builder/docs/game-builder.md) |
| `server-messaging` | Маршрутизация действий агентов | [docs/server-messaging.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/server-messaging/docs/server-messaging.md) |
| `auth` | Проверка полномочий команд | [docs/auth.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/auth/docs/auth.md) |
| `rules-negotiation` | Согласование версий игровых правил | [docs/rules-negotiation.md](https://github.com/Lissgloom/SpaceBattle-draft/blob/rules-negotiation/docs/rules-negotiation.md) |

Сборка в Release с `-warnaserror`, прогон тестов и проверка покрытия `SpaceBattle.Lib` выполняются автоматически в GitHub Actions для каждого PR.

## Как воспроизвести на выбранной ветке

```shell
dotnet restore SpaceBattle.sln
dotnet build SpaceBattle.sln --configuration Release -warnaserror --no-restore
dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage
python .github/scripts/check-coverage.py ./coverage
```

Перед прогоном очистите каталог отчётов, после проверки удалите артефакты.

[AGENTS.md](AGENTS.md), [ADR.md](ADR.md), [ROADMAP.md](ROADMAP.md).
