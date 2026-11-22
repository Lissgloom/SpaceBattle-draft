using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class ArchitectureContractTests
{
    [Fact]
    public void AddPermissionCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(AddPermissionCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void CheckPermissionCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(CheckPermissionCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void RemovePermissionCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(RemovePermissionCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void CheckCollisionsCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(CheckCollisionsCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void CreateCollisionTreeCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(CreateCollisionTreeCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void CreateCollisionInfoCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(CreateCollisionInfoCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void ReadCollisionInfoFileCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(ReadCollisionInfoFileCommand);
        Assert.True(typeof(ICommand).IsAssignableFrom(type));
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
    [Fact]
    public void WriteCollisionInfoFileCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        var type = typeof(WriteCollisionInfoFileCommand);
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
