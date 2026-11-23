using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class LifecycleArchitectureTests
{
    [Fact]
    public void StartCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<StartCommand>();
    }
    [Fact]
    public void StopCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<StopCommand>();
    }
    [Fact]
    public void SendCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<SendCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        var types = typeof(ICommand).Assembly.GetTypes().Where(t => t.Namespace == "SpaceBattle.Lib" && !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)).ToArray();
        Assert.DoesNotContain(types, t => new[] { "Ship", "Asteroid", "Projectile", "GameObject", "ServiceLocator", "Singleton" }.Contains(t.Name));
        Assert.DoesNotContain(types.SelectMany(t => t.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)), f => !f.IsLiteral && (!f.IsInitOnly || f.FieldType.IsArray));
    }
}
