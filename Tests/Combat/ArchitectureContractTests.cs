using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class ArchitectureContractTests
{
    [Fact]
    public void ApplyDamageCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(ApplyDamageCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void DisableEntityCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(DisableEntityCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void CheckGameOverCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(CheckGameOverCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        var types = typeof(ICommand).Assembly.GetTypes().Where(t => t.Namespace == "SpaceBattle.Lib" && !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)).ToArray();
        Assert.DoesNotContain(types, t => new[] { "Ship", "Asteroid", "Projectile", "GameObject", "ServiceLocator", "Singleton" }.Contains(t.Name));
        Assert.DoesNotContain(types.SelectMany(t => t.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)), f => !f.IsLiteral && (!f.IsInitOnly || f.FieldType.IsArray));
    }
}
