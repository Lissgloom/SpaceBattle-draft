# auto-adapter

## 1. Назначение и связь с `С пар`

`1) 11.09.md`, стр. 3–7, и `11) 20.11.md`, Proxy: из сигнатуры команды выводится узкая роль, генерируется адаптер и компилируется фабрика. Вместо генерации исходников используются `DispatchProxy` и деревья выражений.

## 2. Состав модуля

**Core**

- `Core/Adapters/AdapterInterfaceContract.cs`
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

## 3. Поток выполнения, IoC и Scope

. Регистратор сканирует доверенные сборки; выбирает публичные конкретные `ICommand` с суффиксом `Command` и одним публичным конструктором с единственным поддерживаемым интерфейсным аргументом.
. Проверяет иерархию интерфейсов, готовит фабрики и публикует пакет после проверки коллизий.
. Прокси хранит `IGameItem`; доступ к свойству разрешается в текущем Scope в момент обращения.

Полные ключи: `Commands.<FullName>` (точки → `_`, суффикс `Command` сохраняется), `Adapters.<FullName>Adapter` (точки → `_`); алиасы `Commands.<ИмяБезCommand>`, `Adapters.<ИмяИнтерфейса>`. Доступ: `Properties.<Name>`, `Properties.<Name>.Set`. Явные регистрации нужно согласовать с автопланом до публикации.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон **до docs-прохода**: `0b4a28f`, **88 тестов**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 308/308 · 188/188. Повторный запуск не выполнялся.

Проверены геттеры/сеттеры, наследование, смена Scope, непригодные интерфейсы и конфликт регистраций без частичной публикации.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** команда не зависит от прокси; рефлексия и IoC только в инфраструктуре; отдельные контракты и расширяемые фабрики (SOLID). **Граница:** `Core/Adapters/RegisterIoCDependencyAutoAdapterCommand.cs:15–23` сознательно исключает неподдерживаемые роли; не обещает автоматическую замену любого ручного адаптера. Проектный префикс `Adapters.` и алиасы отличаются от примера `Adapter.`.

- **Что произойдёт при одинаковом коротком имени?** Коллизия плана отклоняется, даже если полные имена различны.
- **Почему это не Service Locator в домене?** Разрешение ключей скрыто за узким свойством адаптера.
- **Как сработает смена Scope после создания прокси?** Свойства читают стратегии текущего контекста в момент обращения.
