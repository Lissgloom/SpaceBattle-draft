using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CollisionDataGenerationTests
{
    private static Mock<ICollisionInfoCreatable> CreateInfoContext(
        IEnumerable<Point> first,
        IEnumerable<Point> second,
        int[] rXs,
        int[] rYs,
        int[] rVxs,
        int[] rVys,
        Action<IEnumerable<(int, int, int, int)>> onSet)
    {
        var ctx = new Mock<ICollisionInfoCreatable>();
        ctx.SetupGet(c => c.FirstPoints).Returns(first);
        ctx.SetupGet(c => c.SecondPoints).Returns(second);
        ctx.SetupGet(c => c.Candidates).Returns(
            from x in rXs from y in rYs from vx in rVxs from vy in rVys
            select new CollisionState([x, y], [vx, vy]));
        ctx.SetupSet(c => c.RelativeStates = It.IsAny<IReadOnlyCollection<CollisionState>>())
            .Callback<IReadOnlyCollection<CollisionState>>(states => onSet(states.Select(s => ((int)s.Position(0), (int)s.Position(1), (int)s.Velocity(0), (int)s.Velocity(1)))));
        return ctx;
    }

    [Fact]
    public void Constructors_ShouldThrow_WhenContextIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CreateCollisionInfoCommand(null!));
        Assert.Throws<ArgumentNullException>(() => new CreateCollisionTreeCommand(null!));
    }

    [Fact]
    public void CreateCollisionInfo_ObjectsOverlapAtZeroVelocity_IncludesState()
    {
        IEnumerable<(int, int, int, int)>? result = null;
        var ctx = CreateInfoContext(
            [new Point(0, 0)],
            [new Point(0, 0)],
            [0], [0], [0], [0],
            s => result = s);

        new CreateCollisionInfoCommand(ctx.Object).Execute();

        Assert.NotNull(result);
        Assert.Single(result);
    }

    [Fact]
    public void CreateCollisionInfo_NoCollision_ReturnsEmptyList()
    {
        IEnumerable<(int, int, int, int)>? result = null;
        var ctx = CreateInfoContext(
            [new Point(0, 0)],
            [new Point(10, 10)],
            [0], [0], [0], [0],
            s => result = s);

        new CreateCollisionInfoCommand(ctx.Object).Execute();

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public void CreateCollisionInfo_WithVelocityCollisionOnPath_ReturnsState()
    {
        IEnumerable<(int, int, int, int)>? result = null;
        var ctx = CreateInfoContext(
            [new Point(2, 2)],
            [new Point(0, 0)],
            [0], [0], [4], [4],
            s => result = s);

        new CreateCollisionInfoCommand(ctx.Object).Execute();

        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public void CreateCollisionInfo_WithVelocityNoCollisionOnPath_ReturnsEmpty()
    {
        IEnumerable<(int, int, int, int)>? result = null;
        var ctx = CreateInfoContext(
            [new Point(10, 10)],
            [new Point(0, 0)],
            [0], [0], [1], [1],
            s => result = s);

        new CreateCollisionInfoCommand(ctx.Object).Execute();

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public void CreateCollisionInfo_InvalidPointDimension_ThrowsArgumentException()
    {
        var ctx = CreateInfoContext(
            [new Point(0)],
            [new Point(0, 0)],
            [0], [0], [0], [0],
            _ => { });

        var cmd = new CreateCollisionInfoCommand(ctx.Object);

        Assert.Throws<ArgumentException>(() => cmd.Execute());
    }

    [Fact]
    public void CreateCollisionTreeCommand_ExecutesSuccessfully()
    {
        CollisionTree? createdTree = null;
        var ctx = new Mock<ICollisionTreeCreatable>();
        ctx.SetupGet(c => c.RelativeStates).Returns([(1, 2, 3, 4)]);
        ctx.SetupSet(c => c.Tree = It.IsAny<CollisionTree>())
            .Callback<CollisionTree>(t => createdTree = t);

        new CreateCollisionTreeCommand(ctx.Object).Execute();

        Assert.NotNull(createdTree);
        Assert.True(createdTree.Contains((1, 2, 3, 4)));
    }
}
