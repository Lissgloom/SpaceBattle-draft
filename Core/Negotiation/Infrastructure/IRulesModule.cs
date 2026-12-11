namespace SpaceBattle.Lib.Negotiation.Infrastructure;

public interface IRulesModule
{
    void Register();
}

internal static class RuleModuleFactory
{
    internal static Func<object[], object> NoArguments(Func<object> create) => args => args.Length == 0
        ? create()
        : throw new ArgumentException("Expected no arguments.", nameof(args));

    internal static Func<object[], object> One<T>(Func<T, object> create) => args => args is [T value]
        ? create(value)
        : throw new ArgumentException($"Expected one non-null {typeof(T).Name} argument.", nameof(args));
}


