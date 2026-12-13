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

    internal static IReadOnlyDictionary<MethodInfo, Func<IGameItem, object?>> Compile(Type role)
    {
        var types = role.GetInterfaces().Append(role).ToArray();
        var getters = new Dictionary<MethodInfo, Func<IGameItem, object?>>();
        foreach (var attribute in types.SelectMany(type => type.GetCustomAttributes<AdapterAttribute>()))
        {
            var property = attribute.InterfaceType.GetProperty(attribute.PropertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            if (!types.Contains(attribute.InterfaceType) || property?.GetMethod is not { } getter)
                throw new ArgumentException($"Invalid adapted property '{attribute.PropertyName}' on '{role}'.");

            var method = attribute.StrategyType.GetMethod(attribute.MethodName,
                BindingFlags.Public | BindingFlags.Static | BindingFlags.ExactBinding, null, [typeof(IGameItem)], null);
            if (method is null || method.ContainsGenericParameters || method.ReturnType != property.PropertyType)
                throw new ArgumentException($"Invalid strategy '{attribute.MethodName}' for '{property.Name}'.");

            var item = Expression.Parameter(typeof(IGameItem));
            var call = Expression.Convert(Expression.Call(method, item), typeof(object));
            if (!getters.TryAdd(getter, Expression.Lambda<Func<IGameItem, object?>>(call, item).Compile()))
                throw new ArgumentException($"Multiple strategies for '{property.Name}'.");
        }
        return getters.ToFrozenDictionary();
    }
}