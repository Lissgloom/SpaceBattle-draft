using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class CombatConstructorTests
{
    [Fact] public void ApplyDamageCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new ApplyDamageCommand(null!));
    [Fact] public void DisableEntityCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new DisableEntityCommand(null!));
    [Fact] public void CheckGameOverCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new CheckGameOverCommand(null!));
}
