# shoot

## 1. Назначение и связь с `С пар`

`5) 12.10.md`, раздел «Создать объект», и `7) 26.10.md` §5–6: отделены чтение исходного состояния, инициализация и публикация результата. Это прикладная реализация, не буквальная копия листинга.

## 2. Состав модуля

**Core**

- `Core/Shooting/FireCommand.cs`
- `Core/Shooting/IShootable.cs`
- `Core/Shooting/IWeaponized.cs`
- `Core/Shooting/ProjectileInitializer.cs`
- `Core/Shooting/ProjectileRegistry.cs`
- `Core/Shooting/RegisterIoCDependencyShootCommand.cs`

**Tests**

- `Tests/Shooting/FireCommandTests.cs`
- `Tests/Shooting/ProjectileInitializerTests.cs`
- `Tests/Shooting/ShootArchitectureTests.cs`
- `Tests/Shooting/ShootBoundaryTests.cs`
- `Tests/Shooting/ShootRegistrationTests.cs`

## 3. Поток выполнения, IoC и Scope

. `FireCommand` читает позицию, скорость, направление и контракт инициализатора; валидирует перед инициализацией.
. `ProjectileInitializer` строит снимок; `ProjectileRegistry` публикует запись одним `TryAdd`, существующий ID не заменяется.

Хост запускает `RegisterIoCDependencyShootCommand` в `Scope` каждой игры. `Shooting.Registry` возвращает реестр этой регистрации, `Shooting.Initializer` создаёт инициализатор по GUID, `Commands.Fire` разрешает `Adapters.IShootable` для цели. Повторная регистрация в том же Scope отклоняется целым пакетом; дочерние Scope при отсутствии своей регистрации наследуют родительскую.

## 4. Тесты и проверенные сценарии

Локальный Release-прогон: **94 теста**, без падений и пропусков; `-warnaserror` 0/0. `SpaceBattle.Lib`: **100% / 100%**, Line / Branch: 317/317 · 146/146.

Проверены сбои чтения, вызов инициализатора, отсутствие публикации при невалидном снимке и повторном ID, целостность опубликованной записи.

## 5. «Отче наш», границы и шпаргалка

**Чек-лист:** команда зависит от узкой роли, создание и публикация вынесены из исполнения команды (SRP/DIP/ISP); реализация заменяема (LSP/OCP), глобального реестра нет. **Граница:** атомарна публикация в данном реестре, не весь игровой тик; нет гарантии снимка при конкурентном изменении стрелка извне.

- **Где появляется снаряд?** В момент успешного `TryAdd` в выбранном реестре.
- **Что произойдёт с дубликатом?** Старый снимок останется на месте.
- **Нужен ли класс Ship?** Нет, поведение определяется `IShootable`.
- **Почему два одинаковых GUID не конфликтуют между играми?** В каждом игровом Scope свой экземпляр реестра; тест публикует один GUID через обе фабрики независимо.
