using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class BaseInfrastructureTests : IocFixture
{
    [Fact] public void LongMacroExecutesAllStepsAndPreservesControlPositions()
    {
        const int length = 100_000;
        var count = 0;
        var positions = new List<int>();
        var ordinary = new ActionCommand(() => count++);
        var checkpoint = new ActionCommand(() => positions.Add(count++));
        new MacroCommand(Enumerable.Range(0, length).Select<int, ICommand>(index =>
            index is 0 or length / 2 or length - 1 ? checkpoint : ordinary)).Execute();
        Assert.Equal(length, count);
        Assert.Equal([0, length / 2, length - 1], positions);
        new EmptyCommand().Execute();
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