using System.Reflection;

namespace SpaceBattle.Lib;

internal static class AdapterInterfaceContract
{
    internal static bool IsSupported(Type type)
    {
        if (!type.IsInterface || !type.IsVisible || type.IsGenericType)
            return false;

        return type.GetInterfaces().Append(type).All(HasOnlyPropertyAccessors);
    }

    private static bool HasOnlyPropertyAccessors(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var accessors = new HashSet<MethodInfo>();
        foreach (var property in type.GetProperties(flags))
        {
            if (property.GetIndexParameters().Length != 0 || property.PropertyType.IsByRef ||
                property.PropertyType.IsByRefLike || property.PropertyType.IsPointer || property.PropertyType.IsFunctionPointer)
                return false;

            foreach (var accessor in property.GetAccessors(nonPublic: true))
            {
                if (!accessor.IsPublic || accessor.IsStatic)
                    return false;
                accessors.Add(accessor);
            }
        }

        return type.GetMethods(flags).All(accessors.Contains);
    }
}