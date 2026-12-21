using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class ShootArchitectureTests
{
    [Fact]
    public void FireCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<FireCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        ArchitectureContractAssert.NoGlobalMutableState(typeof(FireCommand).Assembly);
    }
}
