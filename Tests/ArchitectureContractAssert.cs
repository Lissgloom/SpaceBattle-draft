using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;
public static class ArchitectureContractAssert
{
    public static void NoGlobalMutableState(System.Reflection.Assembly assembly)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.DeclaredOnly;
        foreach (var type in assembly.GetTypes())
        {
            if (type.Namespace == "Coverlet.Core.Instrumentation.Tracker" &&
                type.Name.StartsWith(assembly.GetName().Name + "_", StringComparison.Ordinal)) continue;
            if (type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)) continue;
            Assert.False(IsForbiddenTypeName(type.Name), $"Forbidden production type: {type.FullName}");
            Assert.DoesNotContain("Singleton", type.Name, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(type.GetProperties(flags), property => property.Name == "Instance" && property.PropertyType == type);
            foreach (var field in type.GetFields(flags))
            {
                if (field.IsLiteral || (type == typeof(IoC) && field.IsInitOnly && field.FieldType == typeof(ThreadLocal<Scope>))) continue;
                // Conservative allowlist: unknown references and structs may hide a mutable graph.
                Assert.True(field.IsInitOnly && (field.FieldType.IsPrimitive || field.FieldType.IsEnum ||
                    field.FieldType == typeof(string) || field.FieldType == typeof(decimal)),
                    $"Non-constant static state: {type.FullName}.{field.Name}");
            }
        }
    }

    internal static bool IsForbiddenTypeName(string name) => name.Split('`')[0] is
        "IIoc" or "Ship" or "Asteroid" or "Bullet" or "Projectile" or "Player" or "Bag" or "Backpack";

    public static void GameCommand<T>() where T : ICommand
    {
        var type = typeof(T);
        Assert.EndsWith("Command", type.Name);
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
}
