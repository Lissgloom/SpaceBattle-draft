using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class MessagingArchitectureTests
{

    [Fact]
    public void ProductionAssemblyHasNoGlobalMutableFieldsOrConcreteEntities() =>
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
}
