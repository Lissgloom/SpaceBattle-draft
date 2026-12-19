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
        IReadOnlyDictionary<(string, string), CollisionTree> storage)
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

        context.Verify(c => c.PublishResult(It.Is<CollisionCheckResult>(
            result => result.HasCollision && result.CollidedObjects.Count == 1 && result.CollidedObjects.Contains(torpedo))), Times.Once);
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

        context.Verify(c => c.PublishResult(It.Is<CollisionCheckResult>(
            result => !result.HasCollision && result.CollidedObjects.Count == 0)), Times.Once);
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
        var context = CreateContext(ship, new[] { ship, targetTorpedo, targetTorpedo }, storage);

        var cmd = new CheckCollisionsCommand(context.Object);
        cmd.Execute();

        context.Verify(c => c.PublishResult(It.Is<CollisionCheckResult>(
            result => result.CollidedObjects.Count == 1 && ReferenceEquals(result.CollidedObjects[0], targetTorpedo))), Times.Once);
    }

    [Fact]
    public void RejectedPublicationPreservesEntirePreviousSnapshotAndOriginalError()
    {
        var target = CreateMockObj("a", [0, 0], [0, 0]);
        var previous = new CollisionCheckResult([]);
        var published = previous;
        var context = CreateContext(target, [CreateMockObj("b", [1, 0], [0, 0])],
            new Dictionary<(string, string), CollisionTree> { [("a", "b")] = new CollisionTree([(1, 0, 0, 0)]) });
        var error = new InvalidOperationException("Result rejected.");
        context.Setup(x => x.PublishResult(It.IsAny<CollisionCheckResult>())).Callback<CollisionCheckResult>(result =>
        {
            Assert.True(result.HasCollision);
            Assert.Single(result.CollidedObjects);
            Assert.Same(previous, published);
            throw error;
        });
        Assert.Same(error, Assert.Throws<InvalidOperationException>(new CheckCollisionsCommand(context.Object).Execute));
        Assert.False(published.HasCollision);
        Assert.Empty(published.CollidedObjects);
        context.Setup(x => x.PublishResult(It.IsAny<CollisionCheckResult>())).Callback<CollisionCheckResult>(result => published = result);
        new CheckCollisionsCommand(context.Object).Execute();
        Assert.True(published.HasCollision);
        Assert.Single(published.CollidedObjects);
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

    [Fact]
    public void InvalidBroadphaseElementsFailWithoutPublishingEvenWithoutMatchingForms()
    {
        var target = CreateMockObj("a", [0, 0], [0, 0]);
        var storage = new Dictionary<(string, string), CollisionTree>();
        var context = CreateContext(target, [], storage);
        var candidates = new Mock<ICollisionCandidateProvider>();
        var command = new CheckCollisionsCommand(new SpatialCollisionCheckContext(context.Object, candidates.Object));
        candidates.Setup(x => x.GetCandidates(target)).Returns([null!]);
        Assert.Equal("obj", Assert.Throws<ArgumentNullException>(command.Execute).ParamName);
        candidates.Setup(x => x.GetCandidates(target)).Returns([CreateMockObj("b", [0], [0])]);
        Assert.Equal("Position and velocity dimensions must match.", Assert.Throws<ArgumentException>(command.Execute).Message);
        candidates.Setup(x => x.GetCandidates(target)).Returns([CreateMockObj("b", [0, 0], [0])]);
        Assert.Throws<ArgumentException>(command.Execute);
        context.Verify(x => x.PublishResult(It.IsAny<CollisionCheckResult>()), Times.Never);
        candidates.Setup(x => x.GetCandidates(target)).Returns(Array.Empty<ICollisionObject>());
        command.Execute();
        context.Verify(x => x.PublishResult(It.Is<CollisionCheckResult>(result => !result.HasCollision)), Times.Once);
    }
}
