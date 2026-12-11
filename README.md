# SpaceBattle-draft

Учебная библиотека игрового сервера и согласования правил: C#, .NET 10, xUnit, Moq. Это модули и тестовые сценарии, а не готовое сетевое приложение. Общая база — `dev`, каждый модуль — отдельная ветка; памятка `docs/<branch>.md` лежит в самой ветке.

## Карта и архитектура

- `Core/Abstractions`, `Core/Items`: узкие интерфейсы и `GameItem` без конкретных типов кораблей или снарядов. `IReadOnlyGameItem` не обязывает клиента поддерживать запись.
- `Core/Primitives`: неизменяемые `Point`, `Vector`, `Angle`; проверка размерности, явное поведение на числовых границах.
- `Core/Commands`: последовательные команды и локальная композиция, в том числе операции с компенсацией.
- `Core/IoC`, `Core/Scopes`: канонический `SpaceBattle.Lib.IoC.Resolve<T>`, `IoC.Register`, `Scopes.New`, `Scopes.Current`, `Scopes.Current.Set`. `Scopes.New` по умолчанию наследует текущий `Scope`, `new Scope()` создаёт независимый корень. `ThreadLocal<Scope>` задаёт текущий контекст потока; `InSeparateScopeCommand` восстанавливает его в `finally`. Контекст не переносится автоматически через `await`.
- `RedirectingScope.Anchor` — общий родитель: опубликованная конфигурация замораживается; сборка макрокоманды закрепляет одну версию. Независимые `Resolve` могут видеть разные версии. Одиночная и пакетная регистрации выбирают Scope при `Execute`.
- `Tests/`: тесты общей базы и добавления веток; `IocFixture` изолирует текущий контекст.

Пять опор: **SOLID** — узкие роли и зависимости от контрактов; **Command** — единый `void Execute()`; **Adapter** — доступ к свойствам без знания представления; **Factory** — сборка команд отдельно от исполнения; **IoC** — выбор стратегии в нужном `Scope`. `Singleton` запрещён. Инфраструктурная статическая ссылка на `ThreadLocal<Scope>` не является общим экземпляром игры.

## Модули и проверенная база

Единый формат результатов: SHA проверенного снимка, Release `-warnaserror`, число тестов, точные числители и знаменатели Line / Branch по пакету `SpaceBattle.Lib`. Проверка совместимости без коллектора не является свежим замером покрытия. Остальные 12 веток будут заново измерены в своих пакетах ревью.

Замер `dev` для коммита `fix(dev): enforce atomic transactions, pinned scopes, cycle guard, strict CI coverage gate and hardened contracts` (полный SHA: `git log dev -1 --format=%H -- Core Tests` для снимка Фазы 1): Release 0/0, тесты 91/91, Line 336/336, Branch 168/168, Roslyn 0. Замеры `rotate` и `move` публикуются в памятках соответствующих веток тем же способом.

## Как воспроизвести на выбранной ветке

```shell
dotnet restore SpaceBattle.sln
dotnet build SpaceBattle.sln --configuration Release -warnaserror --no-restore
dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage
python .github/scripts/check-coverage.py ./coverage
```

Перед прогоном очистите каталог отчётов, после проверки удалите артефакты. Для привязки результата сохраните `git rev-parse HEAD` и убедитесь, что код и тесты совпадают с этим коммитом. Правила работы — [AGENTS.md](AGENTS.md), решения и границы — [ADR.md](ADR.md), статус интеграции — [ROADMAP.md](ROADMAP.md).
