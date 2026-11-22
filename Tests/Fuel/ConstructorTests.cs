using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class ConstructorTests
{
    [Fact] public void CheckFuelCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new CheckFuelCommand(null!));
    [Fact] public void BurnFuelCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new BurnFuelCommand(null!));
    [Fact] public void RefuelCommandRejectsNull() => Assert.Throws<ArgumentNullException>(() => new RefuelCommand(null!));
}
