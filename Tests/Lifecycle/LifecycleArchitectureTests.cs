using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class LifecycleArchitectureTests
{
    [Fact]
    public void StartCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<StartCommand>();
    }
    [Fact]
    public void StopCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<StopCommand>();
    }
    [Fact]
    public void SendCommandHasOneInterfaceConstructorAndRejectsNull()
    {
        ArchitectureContractAssert.GameCommand<SendCommand>();
    }
    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities()
    {
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
    }
}
