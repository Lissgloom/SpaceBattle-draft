using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class CollisionsArchitectureTests
{
    [Fact]
    public void CheckCollisionsCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<CheckCollisionsCommand>();
    }
    [Fact]
    public void CreateCollisionTreeCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<CreateCollisionTreeCommand>();
    }
    [Fact]
    public void CreateCollisionInfoCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<CreateCollisionInfoCommand>();
    }
    [Fact]
    public void ReadCollisionInfoFileCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<ReadCollisionInfoFileCommand>();
    }
    [Fact]
    public void WriteCollisionInfoFileCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<WriteCollisionInfoFileCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        var types = typeof(ICommand).Assembly.GetTypes().Where(t => t.Namespace == "SpaceBattle.Lib" && !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)).ToArray();
        Assert.DoesNotContain(types, t => new[] { "Ship", "Asteroid", "Projectile", "GameObject", "ServiceLocator", "Singleton" }.Contains(t.Name));
        Assert.DoesNotContain(types.SelectMany(t => t.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)), f => !f.IsLiteral && (!f.IsInitOnly || f.FieldType.IsArray));
    }
}
