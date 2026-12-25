using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class CombatArchitectureTests
{
    [Fact]
    public void ApplyDamageCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<ApplyDamageCommand>();
    }
    [Fact]
    public void DisableEntityCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<DisableEntityCommand>();
    }
    [Fact]
    public void CheckGameOverCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<CheckGameOverCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        ArchitectureContractAssert.GameCommand<CombatTurnCommand>();
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
    }
}
