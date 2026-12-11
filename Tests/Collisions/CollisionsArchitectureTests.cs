using SpaceBattle.Lib;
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
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
    }
}
