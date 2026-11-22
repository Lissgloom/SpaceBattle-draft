using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class CheckCollisionsCommandTests
{
    private static ICollisionObject CreateMockObj(string form, int[] pos, int[] vel)
    {
        var mock = new Mock<ICollisionObject>();
        mock.SetupGet(o => o.Form).Returns(form);
        mock.SetupGet(o => o.Position).Returns(new Point(pos));
        mock.SetupGet(o => o.Velocity).Returns(new Vector(vel));
        return mock.Object;
    }

    private static Mock<ICollisionCheckable> CreateContext(
        ICollisionObject target,
        IEnumerable<ICollisionObject> others,
        IDictionary<(string, string), CollisionTree> storage)
    {
        var context = new Mock<ICollisionCheckable>();
        context.SetupGet(c => c.Target).Returns(target);
        context.SetupGet(c => c.Others).Returns(others);
        context.SetupGet(c => c.Storage).Returns(storage);
        return context;
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenContextIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckCollisionsCommand(null!));
    }

    [Fact]
    public void Execute_DirectTreeHit_SetsHasCollisionTrue()
    {
        var storage = new Dictionary<(string, string), CollisionTree>
        {
            [("ship", "torpedo")] = new CollisionTree(new[] { (1, 1, 1, 1) })
        };
        var ship = CreateMockObj("ship", new[] { 0, 0 }, new[] { 0, 0 });
        var torpedo = CreateMockObj("torpedo", new[] { 1, 1 }, new[] { 1, 1 });
        var context = CreateContext(ship, new[] { torpedo }, storage);

        var cmd = new CheckCollisionsCommand(context.Object);
        cmd.Execute();

        context.VerifySet(c => c.HasCollision = true, Times.Once);
        context.VerifySet(
            c => c.CollidedObjects = It.Is<IReadOnlyCollection<ICollisionObject>>(
                list => list.Count == 1 && list.Contains(torpedo)),
            Times.Once);
    }

    [Fact]
    public void Execute_NoTreeExists_SetsHasCollisionFalse()
    {
        var storage = new Dictionary<(string, string), CollisionTree>();
        var ship = CreateMockObj("ship", new[] { 0, 0 }, new[] { 0, 0 });
        var torpedo = CreateMockObj("torpedo", new[] { 1, 1 }, new[] { 1, 1 });
        var context = CreateContext(ship, new[] { torpedo }, storage);

        var cmd = new CheckCollisionsCommand(context.Object);
        cmd.Execute();

        context.VerifySet(c => c.HasCollision = false, Times.Once);
        context.VerifySet(
            c => c.CollidedObjects = It.Is<IReadOnlyCollection<ICollisionObject>>(list => list.Count == 0),
            Times.Once);
    }

    [Fact]
    public void Execute_FiltersOutTargetItself_AndReturnsCollided()
    {
        var storage = new Dictionary<(string, string), CollisionTree>
        {
            [("ship", "torpedo")] = new CollisionTree(new[] { (1, 0, 0, 0) })
        };
        var ship = CreateMockObj("ship", new[] { 0, 0 }, new[] { 1, 0 });
        var targetTorpedo = CreateMockObj("torpedo", new[] { 1, 0 }, new[] { 1, 0 });
        var context = CreateContext(ship, new[] { ship, targetTorpedo }, storage);

        var cmd = new CheckCollisionsCommand(context.Object);
        cmd.Execute();

        context.VerifySet(
            c => c.CollidedObjects = It.Is<IReadOnlyCollection<ICollisionObject>>(
                list => list.Count == 1 && ReferenceEquals(list.First(), targetTorpedo)),
            Times.Once);
    }

    [Fact]
    public void Execute_InvalidDimension_ThrowsArgumentException()
    {
        var storage = new Dictionary<(string, string), CollisionTree>
        {
            [("ship", "torpedo")] = new CollisionTree(new[] { (0, 0, 0, 0) })
        };
        var ship = CreateMockObj("ship", new[] { 0 }, new[] { 0, 0 });
        var torpedo = CreateMockObj("torpedo", new[] { 1 }, new[] { 1, 1 });
        var context = CreateContext(ship, new[] { torpedo }, storage);

        var cmd = new CheckCollisionsCommand(context.Object);

        Assert.Throws<ArgumentException>(() => cmd.Execute());
    }
}
