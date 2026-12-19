# AGENTS - регламент SpaceBattle-draft

## Архитектурные ограничения

1. **Никакого `Singleton`** и общей изменяемой таблицы игр. Канонический контейнер - `SpaceBattle.Lib.IoC`; не возвращать удалённый `IIoc`. Только инфраструктура держит текущий `ThreadLocal<Scope>`; восстанавливать предыдущий контекст в `finally`, не рассчитывать на перенос через `await`.
2. **SOLID:** игровые свойства доступны через узкие интерфейсы (ISP); чтение не требует права записи (LSP); домен зависит от абстракций (DIP). Расширять поведение стратегией, фабрикой или обёрткой (OCP), не встраивать транспорт, ACL и storage в предметную команду (SRP). Без конкретных классов игровых сущностей, широкого ECS/Composite и копий общих контрактов.
3. **Команды:** доменная команда реализует `ICommand`, принимает узкую роль, проверяет обязательные зависимости, имеет `void Execute()` без `IoC.Resolve`. Регистратор, фабрика, адаптер и переключение контекста - отдельная инфраструктура. Чтение и запись свойств автоадаптера: `Properties.<Name>` и `Properties.<Name>.Set`.
4. **Ветки:** `dev` - общая база, diff каждой дочерней строго `A`. Не создавать, не удалять и не сливать ветки. `main` и `rotate-preexisting` защищены. Не выполнять push и не трогать PR. Соседние учебные материалы - только чтение.
5. **Ноль комментариев в C#:** во всех `.cs`-файлах `Core/` и `Tests/` каждой ветки запрещены однострочные, блочные и XML-документирующие комментарии. Код объясняет себя именами и структурой, документация хранится только в `.md`. Проверять отслеживаемые исходники лексически, не принимая содержимое литералов за комментарии и не удаляя директивы препроцессора.

## Родитель → rebase → дочерние

1. До правок проверить чистоту, SHA и допустимые пути. Изменить `dev` только при необходимости. Проверить и закоммитить родителя, затем синхронизировать все 14 дочерних веток через чистый `git merge dev` без переписывания истории. Для каждой проверить `git merge-base --is-ancestor dev <branch>` и Added-only (только `A`) в `git diff --name-status dev...<branch>`.
2. Только затем править и проверять фича-ветки по одной. Убедиться перед каждым коммитом, что staged diff ровно в разрешённых путях; не смешивать разные модули. Писать Markdown в UTF-8. В docs-only проходе сравнить снимки до/после и не запускать сборку/тесты; результаты кода маркировать историческими.
3. При изменении кода: `restore`, Release `-warnaserror` (0/0), xUnit (0 падений/пропусков), XPlat Code Coverage по `SpaceBattle.Lib` - 100% Line/Branch без исключений. Удалить `coverage` и `TestResults` после чтения XML. Перед сдачей вернуться на чистую `dev`, проверить защищённые SHA и отсутствие сгенерированных артефактов.

## Как ревьюить тесты и решения

- Для staged-свойств использовать `TransactionalGameItem` на границе действия с `IAtomicGameItem`; в предметные адаптеры передавать только `IGameItem`. Проверять отсутствие записей до commit и компенсации при отказе commit (ADR-010). Release-сборка использует `-warnaserror`, а CI отдельно падает при ненулевом дефиците строк или ветвей `SpaceBattle.Lib`.
- Использовать один `ArchitectureContractAssert` для аудита всех production-типов; явно проверять им доменные команды через `GameCommand<T>()`. Для проверки нуля комментариев запускать Roslyn во временном системном каталоге, сверять токены и директивы и удалять сканер в `finally`.

- Проверять не только happy path: отказ до первого побочного эффекта, ошибка в середине действия, границы чисел, таймаут, переполнение, дубли и порядок сообщений там, где применимо.
- Для конкурентных сценариев синхронизировать шаги явно, управлять временем, ограничивать ожидание и проверять итоговое состояние. Для сценария с агентами проверять действия через очередь и итог мира, а не только вызовы mock.
- Проверять владельца изменяемого состояния, место регистрации и что остаётся на хосте. Изоляцию IoC-тестов строить через `IocFixture`, архитектурные проверки - через `ArchitectureContractAssert`. Фиксировать альтернативы и ограничения в ADR, открытые работы - в roadmap; не выдавать покрытие за гарантию интеграции.

## Примеры заданий и проверки

- **dev.** Собрать макрос по спецификации из ЛР 2 и обнаружить рекурсию до исполнения. Контекст сборки хранит активный путь и снимает запись в `finally`. Повтор листа допустим, цикл A → B → A возвращает путь ошибки. [Тесты сборщика](Tests/CreateMacroCommandStrategyTests.cs).
- **Уточнение при работе агента.** Задание «проверить горячую смену» оставляет вопрос: какую версию читает шаг, если конфигурацию сменили между сборкой и исполнением? В [ADR.md](ADR.md) выбран единый снимок для макроса в перенаправляемой области. Собрать план на версии 1, опубликовать версию 2, выполнить старый и собрать новый. Первый публикует оба значения версии 1. При отказе публикации второго другой поток видит зафиксированные значения, компенсации идут в обратном порядке. [Сквозной тест](Tests/MacroCompositionTests.cs).
- **rotate.** Повернуть направление на угловую скорость другой сетки. Без явного приведения запись отклоняется. После пересчёта на общую сетку команда складывает углы. [Проверка](https://github.com/Lissgloom/SpaceBattle-draft/blob/rotate/Tests/Rotation/RotationIntegrationTests.cs).
- **move.** Передать одинаковую скорость через две роли движения. Обе дают одинаковую позицию и сохраняют исходную при переполнении. [Проверка](https://github.com/Lissgloom/SpaceBattle-draft/blob/move/Tests/Movement/MovementIntegrationTests.cs).
- **fuel.** Пройти одинаковый шаг по вектору и по модулю скорости с направлением. Обе модели вызывают Commands.Move, отказ оставляет позицию прежней. [Проверка](https://github.com/Lissgloom/SpaceBattle-draft/blob/fuel/Tests/Fuel/FuelMovementContractTests.cs).
- **shoot.** Отклонить публикацию объекта при пользовательской инициализации. Реестр остаётся пустым, повторная попытка может использовать тот же патрон. [Проверка](https://github.com/Lissgloom/SpaceBattle-draft/blob/shoot/Tests/Shooting/AmmunitionContractTests.cs).
- **combat.** Пропустить проверку исхода после изменения здоровья -> ход отклонён, здоровье сохранено -> [CombatTurnTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/combat/Tests/Combat/CombatTurnTests.cs).
- **start-stop.** Заменить прокси во время сбоя шага -> старый шаг сохраняет новую ссылку -> [RepeaterLifecycleTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/start-stop/Tests/Lifecycle/RepeaterLifecycleTests.cs).
- **storage.** Вызвать сбой декодирования хвоста -> источник сохраняет очередь, назначение отклоняет команды -> [StorageSessionTransferTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/storage/Tests/Storage/StorageSessionTransferTests.cs).
- **collisions.** Сблизить тела из точек 9 и 11 со скоростями +2 и -2 -> сетка и полный перебор находят пару на границе 10 -> [CollisionIndexPipelineTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/collisions/Tests/Collisions/CollisionIndexPipelineTests.cs).
- **gameloop.** Закрыть заполненное назначение после первой из трёх команд -> две оставшиеся исполняются у источника в порядке FIFO -> [ForwardingGameProxyTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/gameloop/Tests/Loop/ForwardingGameProxyTests.cs).
- **auto-adapter.** Передать объект только для чтения -> геттер возвращает 42, роль с сеттером отклоняется при создании -> [AdapterScopeTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/auto-adapter/Tests/Adapters/AdapterScopeTests.cs).
- **game-builder.** Остановить пакет после первой записи -> читатель видит прежний снимок, сбой второй записи сохраняет его -> [GameBuilderRollbackTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/game-builder/Tests/Builder/GameBuilderRollbackTests.cs).
- **server-messaging.** Дождаться ответа в одной игре и таймаута в другой -> каждая команда читает свой Game.Id -> [ProxyBarrierScenarioTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/server-messaging/Tests/Messaging/ProxyBarrierScenarioTests.cs).
- **auth.** Отозвать Move после снимка -> текущий ход разрешён, следующий не меняет позицию -> [AuthConcurrencyTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/auth/Tests/Authorization/AuthConcurrencyTests.cs).
- **rules-negotiation.** Вызвать UpdateSchema внутри WithConfirmed -> ревизия сохранена, после ошибки доступна повторная активация -> [RuleAgreementTests](https://github.com/Lissgloom/SpaceBattle-draft/blob/rules-negotiation/Tests/Negotiation/RuleAgreementTests.cs).
