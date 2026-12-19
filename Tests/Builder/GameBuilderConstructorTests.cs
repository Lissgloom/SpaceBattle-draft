using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class GameBuilderConstructorTests
{
    [Fact] public void CreateSessionScopeBuildCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new CreateSessionScopeBuildCommand(null!));
    [Fact] public void InitializeSessionStorageBuildCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new InitializeSessionStorageBuildCommand(null!));
    [Fact] public void PopulateSessionEntitiesBuildCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new PopulateSessionEntitiesBuildCommand(null!));
}
