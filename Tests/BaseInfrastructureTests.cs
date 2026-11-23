using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class BaseInfrastructureTests : IocFixture
{
    [Fact] public void EmptyAndLongMacroExecute()
    {
        new MacroCommand(Enumerable.Repeat<ICommand>(new EmptyCommand(), 100000)).Execute();
        Assert.Throws<ArgumentNullException>(() => new ActionCommand(null!));
    }

    [Fact] public void AnglesHandleIntegerBoundaries()
    {
        Assert.Equal(int.MaxValue - 1, new Angle(int.MaxValue - 1, int.MaxValue).Numerator);
        Assert.Equal(int.MaxValue - 2,
            (new Angle(int.MaxValue - 1, int.MaxValue) + new Angle(int.MaxValue - 1, int.MaxValue)).Numerator);
        Assert.Equal(int.MaxValue - 1, new Angle(int.MinValue, int.MaxValue).Numerator);
    }
}