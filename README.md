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

## Результаты локального аудита

Все 15 снимков прошли Release `-warnaserror`, тесты без падений и пропусков, 100% строк и ветвей `SpaceBattle.Lib`, проверки Roslyn и Markdown. Все 14 фича-веток добавляют файлы относительно `dev`; `git diff --check` чист. SHA фиксируют снимки до изменения документации и финального rebase.

| Ветка | SHA проверенного снимка | Тесты | Line | Branch | Roslyn: комментарии |
|---|---|---:|---:|---:|---:|
| `dev` | `feec2756ac9117c44783831d13d2e457d359b62c` | 104 | 402/402 | 212/212 | 0 |
| `rotate` | `0fc28baee4b134f2397cc6a4e811409258ba2f04` | 117 | 424/424 | 218/218 | 0 |
| `move` | `5b192e8e4c861abb30e014ca460009e735aa6aec` | 122 | 415/415 | 216/216 | 0 |
| `fuel` | `1b6896c1c9d2ddb8a7b1b7064970e1361a23fba9` | 148 | 519/519 | 278/278 | 0 |
| `shoot` | `345a4e9991caf1ffe463b192d471b0bf3e17b787` | 126 | 469/469 | 244/244 | 0 |
| `combat` | `6f03e979b9458ef8b3d9aea6cb15c997e1ae14f1` | 132 | 464/464 | 250/250 | 0 |
| `start-stop` | `6cd7a6e2e8379607cfbbfc914e13257dd877fabd` | 148 | 512/512 | 260/260 | 0 |
| `storage` | `b760e3f9cc93cdcc8b939eef98500d4fcdb6b5b1` | 167 | 726/726 | 348/348 | 0 |
| `collisions` | `14b54ec014f3b5fe6d164ae1e3d7b900619f8863` | 159 | 625/625 | 318/318 | 0 |
| `gameloop` | `c1f6d371ab4aad0c39b246a7bf1b3b07208f9a90` | 146 | 737/737 | 318/318 | 0 |
| `auto-adapter` | `dd7adefad48c34f283a48c044189d879cd71f1b7` | 145 | 562/562 | 324/324 | 0 |
| `game-builder` | `d2b960a80537929bd91756cb1149d1b943bcccd1` | 150 | 629/629 | 266/266 | 0 |
| `server-messaging` | `69c1fc4fa5562654ac03ee593177773491131f1c` | 174 | 699/699 | 342/342 | 0 |
| `auth` | `d3aeb76df8534d474443ddd24a00cfbeef589390` | 130 | 511/511 | 250/250 | 0 |
| `rules-negotiation` | `c152b4b697350584c421793d99eaa6e8ff6b150f` | 212 | 849/849 | 499/499 | 0 |

Объединённый снимок: **724 теста**, Line **2915/2915**, Branch **1375/1375**. Release `-warnaserror`: 0 предупреждений и ошибок. Roslyn: 0 комментариев в 350 файлах. Markdown: 0 нарушений в 18 файлах. Временная проверка `move` + `rotate` + `auto-adapter` с атрибутом прошла в обоих порядках регистрации (2/2 отдельно). Это локальные результаты, не статус GitHub Actions.

## Как воспроизвести на выбранной ветке

```shell
dotnet restore SpaceBattle.sln
dotnet build SpaceBattle.sln --configuration Release -warnaserror --no-restore
dotnet test ./Tests/SpaceBattle.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory ./coverage
python .github/scripts/check-coverage.py ./coverage
```

Перед прогоном очистите каталог отчётов, после проверки удалите артефакты. Для привязки результата сохраните `git rev-parse HEAD` и убедитесь, что код и тесты совпадают с этим коммитом. Правила работы - [AGENTS.md](AGENTS.md), решения и границы - [ADR.md](ADR.md), статус интеграции - [ROADMAP.md](ROADMAP.md).
