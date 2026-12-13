# Модуль `game-builder`

## 1. Назначение

Модуль собирает игровую сессию из последовательности стадий. Стадии подготавливают дочерний `Scope`, очередь и хранилище, а новые объекты публикуются одним пакетом после успешного завершения плана (ADR-005).

## 2. Компоненты и распределение обязанностей

| Компонент | Тип | Ответственность |
|---|---|---|
| `GameSessionBlueprint`, `GameSessionResult` | Вход и результат | Описывают параметры сборки и собранную сессию. |
| `CommandDrivenGameSessionBuilder` | Координатор | Собирает и выполняет расширяемый план команд. |
| `CreateSessionScopeBuildCommand`, `InitializeSessionStorageBuildCommand`, `PopulateSessionEntitiesBuildCommand` | Команды стадий | Создают контекст, настраивают хранилище и очередь, подготавливают объекты. |
| `SessionBuildTransaction` | Буфер сборки | Собирает записи для одного хранилища и вызывает `SaveBatch`. |
| `InMemorySessionEntityStore`, `DelegateSessionEntityStore` | Реализации хранилища | Публикуют пакет в памяти либо записывают его через внешние операции с компенсацией. |
| `RegisterIoCDependencyGameSessionBuilderCommand` | Регистратор | Публикует фабрики плана и его стадий. |

## 3. Ключи IoC и внешние зависимости

- Регистратор публикует `GameBuilder.Commands.Macro`, `Game.Session.Context.Create`, `Game.Repository.Create`, `Game.Items.Create`, `Game.Session.Scope.Create`, `Game.Session.Build.InitStorage`, `Game.Session.Build.PopulateEntities`, `Game.Session.Builder.Default`.
- Стадия хранилища публикует `Game.Session.Id`, `Engine.Loop.FrameLimit`, `GameBuilder.Repository`, `GameBuilder.Entity.Get`, `Engine.Loop.Container`, `Game.CommandsReceiver` и спецификации из плана сессии.
- Хост предоставляет `Game.Session.CreateCommandQueue` и `Game.Session.WrapReceiver`.

## 4. Гарантии и границы

1. Стадии зависят от отдельных ролей. План расширяется через `AddStep`; стадии разрешаются в дочернем `Scope`, а контекст вызывающей стороны восстанавливается.
2. В памяти `SaveBatch` атомарно заменяет индекс. Внешний адаптер компенсирует записи в обратном порядке; если компенсация тоже не удалась, исходная ошибка остаётся первой в `AggregateException`.
3. Одна сборка публикует пакет только в одно хранилище. Внешняя изоляция действует для вызовов через тот же адаптер, а не для прямых обращений; изменение плана и сторонние эффекты стадий координирует хост.

## 5. Проверка

- Сборка: `Release -warnaserror`, 0 ошибок, 0 предупреждений.
- Тесты: 150 успешных, без пропусков. Покрытие `SpaceBattle.Lib`: строки 629 из 629, ветви 266 из 266.
- Сценарии: изоляция двух сессий, отсутствие промежуточной публикации, отказ нескольких хранилищ и ошибки записи или компенсации.
- Исходный код: 0 комментариев в `.cs`; ветка только добавляет файлы относительно `dev`.
