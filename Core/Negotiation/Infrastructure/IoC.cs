using System;
using System.Collections.Generic;
using System.Threading;

namespace SpaceBattle.Lib.Negotiation.Infrastructure;

// IoC по строковым ключам. Текущий Scope хранится в ThreadLocal: параллельные игры и тесты не делят регистрации.
// Никаких Singleton-сервисов: единый экземпляр регистрируется как стратегия (замыкание) в нужном Scope.
// ВНИМАНИЕ: пока в базовом Core нет IoC со Scope, модуль использует эту инфраструктуру;
// при появлении общего IoC достаточно заменить этот файл и IocScope.cs (см. ADR-0002).
public static class IoC
{
    public static IocScope Root { get; } = new IocScope();

    private static readonly ThreadLocal<IocScope> _current = new(() => Root);

    public static IocScope Current => _current.Value!;

    public static void Register(string key, Func<object[], object> factory) => Current.Set(key, factory);

    public static T Resolve<T>(string key, params object[] args)
    {
        if (!Current.TryGet(key, out var factory) || factory is null)
            throw new KeyNotFoundException($"IoC key '{key}' is not registered in the current scope.");

        var result = factory(args ?? Array.Empty<object>());
        return (T)result;
    }

    // Создаёт дочерний Scope и делает его текущим. Dispose возвращает предыдущий.
    public static IDisposable NewScope() => Enter(new IocScope(Current));

    public static IDisposable Enter(IocScope scope)
    {
        var previous = _current.Value!;
        _current.Value = scope ?? throw new ArgumentNullException(nameof(scope));
        return new ScopeToken(previous);
    }

    private sealed class ScopeToken : IDisposable
    {
        private readonly IocScope _previous;
        private bool _disposed;

        public ScopeToken(IocScope previous) => _previous = previous;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _current.Value = _previous;
        }
    }
}


