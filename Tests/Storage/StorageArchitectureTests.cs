using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class StorageArchitectureTests
{
    [Fact]
    public void CreateGameEntityCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<CreateGameEntityCommand>();
    }
    [Fact]
    public void DeleteGameEntityCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<DeleteGameEntityCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
    }
}
