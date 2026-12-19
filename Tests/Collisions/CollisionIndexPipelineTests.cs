using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class CollisionIndexPipelineTests
{
    private sealed class ContactTable(CollisionTree tree) : IReadOnlyDictionary<(string, string), CollisionTree>
    {
        private readonly Dictionary<(string, string), CollisionTree> _entries = new() { [("a", "b")] = tree };
        public int Count => _entries.Count;
        public IEnumerable<(string, string)> Keys => _entries.Keys;
        public IEnumerable<CollisionTree> Values => _entries.Values;
        public CollisionTree this[(string, string) key] => _entries[key];
        public bool ContainsKey((string, string) key) => _entries.ContainsKey(key);
        public bool TryGetValue((string, string) key, out CollisionTree value) => _entries.TryGetValue(key, out value!);
        public IEnumerator<KeyValuePair<(string, string), CollisionTree>> GetEnumerator() => _entries.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Theory]
    [InlineData(2)]
    [InlineData(9)]
    [InlineData(-1)]
    public void GridMatchesFullScanForMovingBodies(int start)
    {
        var target = new Body("a", new Point(start, 0), new Vector(2, 0));
        var hit = new Body("b", new Point(start + 2, 0), new Vector(-2, 0));
        var miss = new Body("b", new Point(start + 2, 1), new Vector(-2, 0));
        var distant = new Body("b", new Point(start + 40, 0), new Vector(-2, 0));
        ICollisionObject[] bodies = [target, hit, miss, distant];
        var grid = new SpatialGridIndex(2, 10, 4);
        foreach (var body in bodies) grid.Upsert(body);
        var plan = new Plan(new Point(0, 0), new Point(0, 0), new CollisionState([2, 0], [-4, 0]));
        new CreateCollisionInfoCommand(plan).Execute();
        new BuildCollisionIndexCommand(plan).Execute();
        var table = new ContactTable(plan.Index);
        Assert.IsNotAssignableFrom<IDictionary<(string, string), CollisionTree>>(table);
        var context = new Mock<ICollisionCheckable>(MockBehavior.Strict);
        context.SetupGet(x => x.Target).Returns(target);
        context.SetupGet(x => x.Others).Returns(bodies);
        context.SetupGet(x => x.Storage).Returns(table);
        var results = new List<CollisionCheckResult>();
        context.Setup(x => x.PublishResult(It.IsAny<CollisionCheckResult>())).Callback<CollisionCheckResult>(results.Add);

        new CheckCollisionsCommand(context.Object).Execute();
        new CheckCollisionsCommand(new SpatialCollisionCheckContext(context.Object, grid)).Execute();

        Assert.Equal(2, results.Count);
        Assert.Same(hit, Assert.Single(results[0].CollidedObjects));
        Assert.Equal(results[0].HasCollision, results[1].HasCollision);
        Assert.Equal(results[0].CollidedObjects.ToArray(), results[1].CollidedObjects.ToArray());
    }

    [Fact]
    public void MovingObstacleCrossesTargetBetweenTicksAfterFileRoundTrip()
    {
        var target = new Body("target", new Point(0, 0), new Vector(3, 0));
        var obstacle = new Body("obstacle", new Point(2, 0), new Vector(-3, 0));
        Assert.NotEqual(target.Position, obstacle.Position);
        Assert.NotEqual(target.Position + target.Velocity, obstacle.Position + obstacle.Velocity);
        var plan = new Plan(new Point(0, 0), new Point(0, 0), new CollisionState([2, 0], [-6, 0]));
        new CreateCollisionInfoCommand(plan).Execute();
        Assert.Single(plan.RelativeStates);
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".txt");
        try
        {
            var file = new CollisionFile(path, plan.RelativeStates.Select(s =>
                (checked((int)s.Position(0)), checked((int)s.Position(1)), checked((int)s.Velocity(0)), checked((int)s.Velocity(1)))).ToArray());
            new WriteCollisionInfoFileCommand(file).Execute();
            new ReadCollisionInfoFileCommand(file).Execute();
            new CreateCollisionTreeCommand(file).Execute();
            var grid = new SpatialGridIndex(2, 1, 2);
            grid.Upsert(target);
            grid.Upsert(obstacle);
            for (var i = 0; i < 200; i++)
                grid.Upsert(new Body("obstacle", new Point(100 + i, 100), new Vector(0, 0)));
            var context = new Mock<ICollisionCheckable>(MockBehavior.Strict);
            context.SetupGet(x => x.Target).Returns(target);
            context.SetupGet(x => x.Storage).Returns(new Dictionary<(string, string), CollisionTree> { [("target", "obstacle")] = file.Tree });
            context.Setup(x => x.PublishResult(It.IsAny<CollisionCheckResult>())).Callback<CollisionCheckResult>(result =>
            {
                Assert.True(result.HasCollision);
                Assert.Same(obstacle, Assert.Single(result.CollidedObjects));
            });
            new CheckCollisionsCommand(new SpatialCollisionCheckContext(context.Object, grid)).Execute();
            context.Verify(x => x.PublishResult(It.IsAny<CollisionCheckResult>()), Times.Once);
        }
        finally { File.Delete(path); }
    }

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
        check.Verify(x => x.PublishResult(It.Is<CollisionCheckResult>(result =>
            result.HasCollision && result.CollidedObjects.Count == 1 && result.CollidedObjects.Contains(hit))), Times.Once);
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

    private sealed class CollisionFile(string path, IEnumerable<(int, int, int, int)> states)
        : ICollisionFileReadable, ICollisionFileWritable, ICollisionTreeCreatable
    {
        public string FilePath => path;
        public IEnumerable<(int, int, int, int)> RelativeStates => states;
        public IEnumerable<(int, int, int, int)> Quads { get; set; } = [];
        IEnumerable<(int, int, int, int)> ICollisionTreeCreatable.RelativeStates => Quads;
        public CollisionTree Tree { get; set; } = null!;
    }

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