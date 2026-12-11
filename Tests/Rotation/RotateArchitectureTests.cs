using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class RotateArchitectureTests
{
    [Fact]
    public void RotateCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<RotateCommand>();
    }
}
