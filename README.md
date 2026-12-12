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

Фаза 5 проверила `dev` и 14 модулей: `rotate`, `move`, `fuel`, `shoot`, `combat`, `start-stop`, `storage`, `collisions`, `gameloop`, `auto-adapter`, `game-builder`, `server-messaging`, `auth`, `rules-negotiation`. Каждый feature-снимок добавляет файлы к `dev`, не заменяя общие; `git diff --check` не выявил ошибок. Roslyn не обнаружил комментариев в проверенных C#-снимках.

| Снимок | Тесты | Строки | Ветви |
|---|---:|---:|---:|
| `dev` (замер Фазы 1, `4653f5e`) | 91/91 | 336/336 | 168/168 |
| `game-builder` | 132/132 | 523/523 | 206/206 |
| `server-messaging` | 155/155 | 588/588 | 282/282 |
| `rules-negotiation` | 197/197 | 766/766 | 443/443 |
| Объединённый снимок Фазы 5 (временный, без слияния веток) | 652/652 | 2553/2553 | 1211/1211 |

Объединённый снимок прошёл Release `-warnaserror` без ошибок и предупреждений, без пропущенных тестов. Покрытие измерено штатным Cobertura-чекером для `SpaceBattle.Lib`. Индивидуальные результаты остальных модулей приведены в их `docs/<branch>.md`. Этот аудит не заменяет сквозную проверку хоста.

## Как воспроизвести на выбранной ветке

```shell
dotnet restore SpaceBattle.sln
dotnet build SpaceBattle.sln --configuration Release -warnaserror --no-restore
dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage
python .github/scripts/check-coverage.py ./coverage
```

Перед прогоном очистите каталог отчётов, после проверки удалите артефакты. Для привязки результата сохраните `git rev-parse HEAD` и убедитесь, что код и тесты совпадают с этим коммитом. Правила работы — [AGENTS.md](AGENTS.md), решения и границы — [ADR.md](ADR.md), статус интеграции — [ROADMAP.md](ROADMAP.md).
