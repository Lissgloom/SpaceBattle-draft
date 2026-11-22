using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class ArchitectureContractTests
{
    [Fact]
    public void CreateGameEntityCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(CreateGameEntityCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void DeleteGameEntityCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(DeleteGameEntityCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void AddToStorageCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(AddToStorageCommand);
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
