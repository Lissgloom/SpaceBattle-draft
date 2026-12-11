using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;
public static class ArchitectureContractAssert
{
    public static void NoGlobalMutableState(Assembly assembly)
    {
        const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        const BindingFlags flags = BindingFlags.Static | declared;
        NoCoverageExclusion(assembly);
        foreach (var module in assembly.GetModules()) NoCoverageExclusion(module);
        foreach (var type in assembly.GetTypes())
        {
            if (type.Namespace == "Coverlet.Core.Instrumentation.Tracker" &&
                type.Name.StartsWith(assembly.GetName().Name + "_", StringComparison.Ordinal)) continue;
            NoCoverageExclusion(type);
            foreach (var member in type.GetMembers(declared | BindingFlags.Static | BindingFlags.Instance))
                NoCoverageExclusion(member);
            Assert.False(IsForbiddenTypeName(type.Name), $"Forbidden production type: {type.FullName}");
            Assert.DoesNotContain("Singleton", type.Name, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(type.GetProperties(flags), property => property.Name == "Instance" && property.PropertyType == type);
            foreach (var field in type.GetFields(flags))
            {
                Assert.True(IsAllowedStaticField(type, field),
                    $"Non-constant static state: {type.FullName}.{field.Name}");
            }
        }
    }

    private static void NoCoverageExclusion(ICustomAttributeProvider member) =>
        Assert.False(member.IsDefined(typeof(ExcludeFromCodeCoverageAttribute), false), $"Coverage exclusion: {member}");

    private static bool IsAllowedStaticField(Type owner, FieldInfo field)
    {
        var value = field.FieldType;
        if (field.IsLiteral) return true;
        if (owner == typeof(IoC) && field.Name == "Current" && value == typeof(ThreadLocal<Scope>)) return field.IsInitOnly;
        if (field.IsInitOnly && (value.IsPrimitive || value.IsEnum || value == typeof(string) || value == typeof(decimal))) return true;
        if (!field.IsDefined(typeof(CompilerGeneratedAttribute), false) && !owner.IsDefined(typeof(CompilerGeneratedAttribute), false)) return false;
        return typeof(Delegate).IsAssignableFrom(value) ||
            (field.IsInitOnly && value == owner && owner.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length == 0) ||
            (field.IsInitOnly && owner.Name.StartsWith("<PrivateImplementationDetails>", StringComparison.Ordinal) && value.IsValueType);
    }

    internal static bool IsForbiddenTypeName(string name) => name.Split('`')[0] is
        "IIoc" or "Ship" or "Asteroid" or "Bullet" or "Projectile" or "Player" or "Bag" or "Backpack";

    public static void GameCommand<T>() where T : ICommand
    {
        var type = typeof(T);
        Assert.EndsWith("Command", type.Name);
        var constructor = Assert.Single(type.GetConstructors());
        var role = Assert.Single(constructor.GetParameters()).ParameterType;
        Assert.True(role.IsInterface && role != typeof(IGameItem) && role != typeof(IReadOnlyGameItem) && role != typeof(ICommand),
            $"{type.FullName} must depend on a specific capability.");
        var error = Assert.Throws<TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
        var execute = Assert.Single(type.GetInterfaceMap(typeof(ICommand)).TargetMethods);
        Assert.Equal(typeof(void), execute.ReturnType);
        Assert.Empty(execute.GetParameters());
        Assert.DoesNotContain(Calls(execute), method => method.DeclaringType == typeof(IoC) && method.Name == nameof(IoC.Resolve));
    }

    private static IEnumerable<MethodBase> Calls(MethodInfo method)
    {
        var codes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(OpCode))
            .Select(field => (OpCode)field.GetValue(null)!).ToDictionary(code => unchecked((ushort)code.Value));
        var bytes = method.GetMethodBody()!.GetILAsByteArray()!;
        for (var offset = 0; offset < bytes.Length;)
        {
            ushort key = bytes[offset++];
            if (key == 0xfe) key = (ushort)(0xfe00 | bytes[offset++]);
            var operand = codes[key].OperandType;
            if (operand == OperandType.InlineMethod)
                yield return method.Module.ResolveMethod(BitConverter.ToInt32(bytes, offset),
                    method.DeclaringType!.GetGenericArguments(), method.GetGenericArguments())!;
            offset += operand switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => checked(4 + 4 * BitConverter.ToInt32(bytes, offset)),
                _ => 4
            };
        }
    }
}
