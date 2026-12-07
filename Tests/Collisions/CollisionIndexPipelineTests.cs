using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class CollisionIndexPipelineTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void GeneratedStatesAreIndexedAndQueriedWithoutTruncatingAxes(int dimension)
    {
        var zero = new int[dimension];
        var offset = new int[dimension];
        offset[^1] = 1;
        var candidate = new CollisionState(offset.Select(static x => (long)x), new long[dimension]);
        var plan = new Plan(new Point(offset), new Point(zero), candidate);
        new CreateCollisionInfoCommand(plan).Execute();
        new BuildCollisionIndexCommand(plan).Execute();
        var target = new Body("a", new Point(zero), new Vector(zero));
        var hit = new Body("b", new Point(offset), new Vector(zero));
        var miss = new Body("b", new Point(zero), new Vector(zero));
        var check = new Mock<ICollisionCheckable>();
        check.SetupGet(x => x.Target).Returns(target);
        check.SetupGet(x => x.Others).Returns([target, hit, miss]);
        check.SetupGet(x => x.Storage).Returns(new Dictionary<(string, string), CollisionTree> { [("a", "b")] = plan.Index });
        new CheckCollisionsCommand(check.Object).Execute();
        check.VerifySet(x => x.HasCollision = true, Times.Once);
        check.VerifySet(x => x.CollidedObjects = It.Is<IReadOnlyCollection<ICollisionObject>>(list => list.Count == 1 && list.Contains(hit)), Times.Once);
    }

    [Fact]
    public void InvalidIndexPlanDoesNotPublish()
    {
        ArchitectureContractAssert.GameCommand<BuildCollisionIndexCommand>();
        var plan = new Mock<ICollisionIndexBuildable>();
        plan.SetupGet(x => x.RelativeStates).Returns((IEnumerable<CollisionState>)null!);
        Assert.Throws<ArgumentNullException>(new BuildCollisionIndexCommand(plan.Object).Execute);
        plan.SetupGet(x => x.RelativeStates).Returns([new CollisionState([0], [0]), null!]);
        Assert.Throws<ArgumentNullException>(new BuildCollisionIndexCommand(plan.Object).Execute);
        plan.VerifySet(x => x.Index = It.IsAny<CollisionTree>(), Times.Never);
    }

    private sealed record Body(string Form, Point Position, Vector Velocity) : ICollisionObject;

    private sealed class Plan(Point first, Point second, CollisionState candidate) : ICollisionInfoCreatable, ICollisionIndexBuildable
    {
        public IEnumerable<Point> FirstPoints => [first];
        public IEnumerable<Point> SecondPoints => [second];
        public IEnumerable<CollisionState> Candidates => [candidate];
        public IReadOnlyCollection<CollisionState> RelativeStates { get; set; } = [];
        IEnumerable<CollisionState> ICollisionIndexBuildable.RelativeStates => RelativeStates;
        public CollisionTree Index { get; set; } = null!;
    }
}