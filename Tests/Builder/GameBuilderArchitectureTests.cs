using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class GameBuilderArchitectureTests
{
    [Fact]
    public void CreateSessionScopeBuildCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<CreateSessionScopeBuildCommand>();
    }
    [Fact]
    public void InitializeSessionStorageBuildCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<InitializeSessionStorageBuildCommand>();
    }
    [Fact]
    public void PopulateSessionEntitiesBuildCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<PopulateSessionEntitiesBuildCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities() =>
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
}
