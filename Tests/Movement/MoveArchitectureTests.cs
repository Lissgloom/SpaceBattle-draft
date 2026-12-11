using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class MoveArchitectureTests
{
    [Fact]
    public void MoveCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<MoveCommand>();
    }
}
