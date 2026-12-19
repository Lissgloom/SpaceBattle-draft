using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;
public class AuthArchitectureTests
{
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableState() =>
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);

    [Fact] public void CommandsHaveNarrowConstructors()
    {
        ArchitectureContractAssert.GameCommand<CheckPermissionCommand>();
        ArchitectureContractAssert.GameCommand<AddPermissionCommand>();
        ArchitectureContractAssert.GameCommand<RemovePermissionCommand>();
    }
}
