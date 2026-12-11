using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class GameLoopArchitectureTests
{
    [Fact]
    public void GameLoopCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<GameLoopCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
    }
}
