using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class FuelArchitectureTests
{
    [Fact]
    public void CheckFuelCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<CheckFuelCommand>();
    }
    [Fact]
    public void BurnFuelCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<BurnFuelCommand>();
    }
    [Fact]
    public void RefuelCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<RefuelCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
    }
}
