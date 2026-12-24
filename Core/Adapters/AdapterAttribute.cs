using System.Collections.Frozen;
using System.Linq.Expressions;
using System.Reflection;

namespace SpaceBattle.Lib;

[AttributeUsage(AttributeTargets.Interface, AllowMultiple = true, Inherited = false)]
public sealed class AdapterAttribute(Type interfaceType, string propertyName, Type strategyType, string methodName) : Attribute
{
    public Type InterfaceType { get; } = interfaceType;
    public string PropertyName { get; } = propertyName;
    public Type StrategyType { get; } = strategyType;
    public string MethodName { get; } = methodName;

    internal static IReadOnlyDictionary<MethodInfo, Func<IReadOnlyGameItem, object?>> Compile(Type role)
    {
        var types = role.GetInterfaces().Append(role).ToArray();
        var getters = new Dictionary<MethodInfo, Func<IReadOnlyGameItem, object?>>();
        foreach (var attribute in types.SelectMany(type => type.GetCustomAttributes<AdapterAttribute>()))
        {
            var property = attribute.InterfaceType.GetProperty(attribute.PropertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            if (!types.Contains(attribute.InterfaceType) || property?.GetMethod is not { } getter)
                throw new ArgumentException($"Invalid adapted property '{attribute.PropertyName}' on '{role}'.");

            var method = attribute.StrategyType.GetMethod(attribute.MethodName,
                BindingFlags.Public | BindingFlags.Static | BindingFlags.ExactBinding, null, [typeof(IReadOnlyGameItem)], null);
            if (method is null && types.SelectMany(type => type.GetProperties()).Any(p => p.CanWrite))
                method = attribute.StrategyType.GetMethod(attribute.MethodName,
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.ExactBinding, null, [typeof(IGameItem)], null);
            AdapterGuard.RejectArgument(method is null || method.ContainsGenericParameters || method.ReturnType != property.PropertyType,
                $"Invalid strategy '{attribute.MethodName}' for '{property.Name}'.");

            var item = Expression.Parameter(typeof(IReadOnlyGameItem));
            var call = Expression.Convert(Expression.Call(method, Expression.Convert(item, method.GetParameters()[0].ParameterType)), typeof(object));
            var read = Expression.Lambda<Func<IReadOnlyGameItem, object?>>(call, item).Compile();
            AdapterGuard.RejectArgument(!getters.TryAdd(getter, read),
                $"Multiple strategies for '{property.Name}'.");
        }
        return getters.ToFrozenDictionary();
    }
}