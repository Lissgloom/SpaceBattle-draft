# auto-adapter

## 1. Назначение и связь с `С пар`

`1) 11.09.md`, стр. 3–7, `3) 28.09.md` и `11) 20.11.md`, Proxy: из сигнатуры команды выводится узкая роль, генерируется адаптер и компилируется фабрика. Вместо генерации исходников используются `DispatchProxy` и деревья выражений.

## 2. Состав модуля

**Core**

- `Core/Adapters/AdapterInterfaceContract.cs`
- `Core/Adapters/AutoAdapterScopePublication.cs` — политики конфликтов и пакетная публикация.
- `Core/Adapters/CommandRegistrationDescriptor.cs`
- `Core/Adapters/DynamicAdapterFactory.cs`
- `Core/Adapters/IAdapterFactory.cs`
- `Core/Adapters/IoCAdapterProxy.cs`
- `Core/Adapters/RegisterIoCDependencyAutoAdapterCommand.cs`

**Tests**

- `Tests/Adapters/AdapterBoundaryTests.cs`
- `Tests/Adapters/AdapterScopeTests.cs`
- `Tests/Adapters/AdapterTestCommands.cs`
- `Tests/Adapters/DynamicAdapterFactoryTests.cs`
- `Tests/Adapters/RegisterIoCDependencyAutoAdapterCommandTests.cs`
- `docs/auto-adapter.md`

## 3. Поток выполнения, IoC и Scope

. Регистратор сканирует доверенные сборки; выбирает публичные конкретные `ICommand` с суффиксом `Command` и одним публичным конструктором с единственным поддерживаемым интерфейсным аргументом.
. Проверяет иерархию интерфейсов, готовит фабрики и публикует пакет после проверки коллизий.
. Прокси хранит `IGameItem`; доступ к свойству разрешается в текущем Scope в момент обращения.

Полные ключи: `Commands.<FullName>` (точки → `_`, суффикс `Command` сохраняется), `Adapters.<FullName>Adapter` (точки → `_`); алиасы `Commands.<ИмяБезCommand>`, `Adapters.<ИмяИнтерфейса>`. Доступ: `Properties.<Name>`, `Properties.<Name>.Set`. Явные регистрации нужно согласовать с автопланом до публикации.

## 4. Тесты и проверенные сценарии


Проверены геттеры/сеттеры, наследование, смена Scope и три политики: `FailOnConflict` (по умолчанию) отклоняет пакет, `SkipExisting` сохраняет локальные регистрации, `Overwrite` заменяет их. Унаследованные ключи не считаются локальным конфликтом. Фабрики существующих ключей не вызываются при проверке. Явный план `Register` отклоняет события, индексаторы, generic-методы и обычные методы целиком; автопоиск по сборкам по-прежнему пропускает неподходящие команды.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** команда не зависит от прокси; рефлексия и IoC только в инфраструктуре; отдельные контракты и расширяемые фабрики (SOLID). **Граница:** `Core/Adapters/RegisterIoCDependencyAutoAdapterCommand.cs:15–23` сознательно исключает неподдерживаемые роли; не обещает автоматическую замену любого ручного адаптера. Проектный префикс `Adapters.` и алиасы отличаются от примера `Adapter.`.

- **Что произойдёт при одинаковом коротком имени?** Коллизия плана отклоняется, даже если полные имена различны.
- **Почему `SkipExisting` атомарна?** Публичная `DependencyRegistrationCommand` пытается опубликовать весь пакет с `rejectExisting: true`. При отказе удаляются ключи, которые `ContainsLocalKey` уже видит в локальном Scope, и пакет пробуется снова. Неудачная попытка ничего не пишет; каждый повтор уменьшает пакет. Ключи в `Scope` не удаляются, поэтому повтор не может затереть ручную регистрацию. Заморозка отклоняет даже пустой пакет. `UnsafeAccessor` удалён; все политики используют штатную валидацию ключей.
- **Почему это не Service Locator в домене?** Разрешение ключей скрыто за узким свойством адаптера.
- **Как сработает смена Scope после создания прокси?** Свойства читают стратегии текущего контекста в момент обращения.

[F-P2-06] Resolve adapters consistently through the short alias under SkipExisting.

Release (-warnaserror): 0 errors, 0 warnings. 128 tests, 0 failures, 0 skipped. SpaceBattle.Lib: Line 467/467, Branch 264/264 (100% Line / 100% Branch). Roslyn: 55 files, 0 comments, tokens and directives preserved.
