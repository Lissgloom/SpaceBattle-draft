using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class SpatialGridTests : IocFixture
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void BroadphaseFeedsOnlyLocalObjectsIntoNarrowphase(int dimension)
    {
        CollisionsBroadphaseRegistration.Create().Execute();
        var grid = IoC.Resolve<SpatialGridIndex>("Collisions.SpatialGrid.Create", dimension, 10);
        Assert.NotSame(grid, IoC.Resolve<SpatialGridIndex>("Collisions.SpatialGrid.Create", dimension, 10));
        var targetPoint = new int[dimension]; targetPoint[0] = 9;
        var neighborPoint = new int[dimension]; neighborPoint[0] = 10;
        var target = new Body(new Point(targetPoint));
        var neighbor = new Body(new Point(neighborPoint));
        grid.Upsert(target);
        grid.Upsert(neighbor);
        var distant = Enumerable.Range(1, 100).Select(i =>
        {
            var coords = new int[dimension]; coords[0] = checked(i * 100);
            var item = new Mock<ICollisionObject>(MockBehavior.Strict);
            item.SetupGet(x => x.Position).Returns(new Point(coords));
            grid.Upsert(item.Object);
            return item;
        }).ToArray();
        Assert.Same(neighbor, Assert.Single(grid.GetCandidates(target)));
        Assert.Same(target, Assert.Single(grid.GetCandidates(neighbor)));

        var offset = new long[dimension]; offset[0] = 1;
        var tree = new CollisionTree([]);
        tree.Add(new CollisionState(offset, new long[dimension]));
        var context = new Mock<ICollisionCheckable>(MockBehavior.Strict);
        context.SetupGet(x => x.Target).Returns(target);
        context.SetupGet(x => x.Storage).Returns(new Dictionary<(string, string), CollisionTree> { [("form", "form")] = tree });
        context.SetupSet(x => x.HasCollision = true);
        IReadOnlyCollection<ICollisionObject> collisions = [];
        context.SetupSet(x => x.CollidedObjects = It.IsAny<IReadOnlyCollection<ICollisionObject>>())
            .Callback<IReadOnlyCollection<ICollisionObject>>(value => collisions = value);
        IoC.Resolve<ICommand>("Collisions.Broadphase.Check", context.Object, grid).Execute();
        context.VerifySet(x => x.HasCollision = true, Times.Once);
        Assert.Same(neighbor, Assert.Single(collisions));
        foreach (var item in distant) item.VerifyGet(x => x.Position, Times.Once);
    }

    [Theory]
    [InlineData(-1, 0, 10)]
    [InlineData(-10, -11, 10)]
    [InlineData(int.MinValue, int.MinValue + 10, int.MaxValue)]
    [InlineData(int.MaxValue, int.MaxValue - 10, int.MinValue)]
    public void FloorsNegativeCoordinatesWithoutOverflow(int center, int adjacent, int distant)
    {
        var grid = new SpatialGridIndex(1, 10);
        var target = new Body(new Point(center));
        var neighbor = new Body(new Point(adjacent));
        grid.Upsert(neighbor);
        grid.Upsert(new Body(new Point(distant)));
        Assert.Same(neighbor, Assert.Single(grid.GetCandidates(target)));
    }

    [Fact]
    public void UpsertRelocatesWithoutDuplicatesAndRemovalIsIdempotent()
    {
        var grid = new SpatialGridIndex(1, 10);
        var oldArea = new Body(new Point(0));
        var newArea = new Body(new Point(100));
        var item = new Body(new Point(1));
        grid.Upsert(oldArea);
        grid.Upsert(item);
        grid.Upsert(item);
        Assert.Same(item, Assert.Single(grid.GetCandidates(oldArea)));
        item.Position = new Point(100);
        grid.Upsert(item);
        Assert.Empty(grid.GetCandidates(oldArea));
        Assert.Same(item, Assert.Single(grid.GetCandidates(newArea)));
        Assert.True(grid.Remove(item));
        Assert.False(grid.Remove(item));
        Assert.Empty(grid.GetCandidates(newArea));
    }

    [Fact]
    public void RejectsInvalidInputsWithoutChangingExistingBuckets()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGridIndex(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGridIndex(1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGridIndex(1, -1));
        var grid = new SpatialGridIndex(1, 1);
        Assert.Throws<ArgumentNullException>(() => grid.Upsert(null!));
        Assert.Throws<ArgumentNullException>(() => grid.Remove(null!));
        Assert.Throws<ArgumentNullException>(() => grid.GetCandidates(null!));
        Assert.Throws<ArgumentNullException>(() => grid.Upsert(new Body(new Point(0)) { Position = null! }));
        var item = new Body(new Point(0));
        grid.Upsert(item);
        item.Position = new Point(0, 0);
        Assert.Throws<ArgumentException>(() => grid.Upsert(item));
        Assert.Throws<ArgumentException>(() => grid.GetCandidates(item));
        Assert.Same(item, Assert.Single(grid.GetCandidates(new Body(new Point(0)))));
        Assert.Throws<ArgumentNullException>(() => new SpatialCollisionCheckContext(null!, grid));
        Assert.Throws<ArgumentNullException>(() => new SpatialCollisionCheckContext(Mock.Of<ICollisionCheckable>(), null!));
        ArchitectureContractAssert.GameCommand<CheckCollisionsCommand>();
    }

    private sealed class Body(Point position) : ICollisionObject
    {
        public Point Position { get; set; } = position;
        public string Form => "form";
        public Vector Velocity => new(new int[Position.Dimension]);
    }

    [Fact]
    public void RelocationsAndRemovalDoNotKeepEmptyBuckets()
    {
        var grid = new SpatialGridIndex(1, 1, 0);
        var field = typeof(SpatialGridIndex).GetField("_cells", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var buckets = Assert.IsAssignableFrom<System.Collections.IDictionary>(field.GetValue(grid));
        var item = new Body(new Point(0));
        for (var i = 0; i < 100; i++)
        {
            item.Position = new Point(i);
            grid.Upsert(item);
            Assert.Single(buckets.Keys);
        }
        Assert.True(grid.Remove(item));
        Assert.Empty(buckets);
    }

    [Fact]
    public void RejectsInvalidFactoryArgumentsAndPublishesOnlyToWritableScope()
    {
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        scope.Freeze();
        var registration = CollisionsBroadphaseRegistration.Create();
        Assert.Throws<InvalidOperationException>(registration.Execute);
        Assert.False(scope.ContainsLocalKey("Collisions.SpatialGrid.Create"));
        Assert.False(scope.ContainsLocalKey("Collisions.Broadphase.Check"));
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            registration.Execute();
            Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Collisions.SpatialGrid.Create", 2));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Collisions.SpatialGrid.Create", 2, 10, 1, 0));
            Assert.Throws<ArgumentNullException>(() => IoC.Resolve<object>("Collisions.SpatialGrid.Create", 2, null!));
            Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Collisions.Broadphase.Check"));
            Assert.Throws<ArgumentNullException>(() => IoC.Resolve<object>("Collisions.Broadphase.Check", Mock.Of<ICollisionCheckable>(), null!));
        }), new Scope(scope)).Execute();
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void ConfiguredDistanceVisitsTwoRingsWithoutInspectingFarObjects(int dimension)
    {
        CollisionsBroadphaseRegistration.Create().Execute();
        var grid = IoC.Resolve<SpatialGridIndex>("Collisions.SpatialGrid.Create", dimension, 10, 11);
        var origin = new int[dimension]; origin[0] = 9;
        var near = new int[dimension]; near[0] = 20;
        var target = new Body(new Point(origin));
        var candidate = new Body(new Point(near));
        grid.Upsert(target);
        grid.Upsert(candidate);
        var distant = Enumerable.Range(1, 100).Select(i =>
        {
            var coords = new int[dimension]; coords[0] = checked(i * 100);
            var mock = new Mock<ICollisionObject>(MockBehavior.Strict);
            mock.SetupGet(x => x.Position).Returns(new Point(coords));
            grid.Upsert(mock.Object);
            return mock;
        }).ToArray();
        Assert.Same(candidate, Assert.Single(grid.GetCandidates(target)));
        Assert.Same(target, Assert.Single(grid.GetCandidates(candidate)));
        foreach (var mock in distant) mock.VerifyGet(x => x.Position, Times.Once);
    }

    [Fact]
    public void ZeroDistanceUsesOnlyCurrentCellAndExcessiveNeighborhoodIsRejected()
    {
        var grid = new SpatialGridIndex(1, 10, 0);
        var target = new Body(new Point(9));
        var sameCell = new Body(new Point(8));
        grid.Upsert(target);
        grid.Upsert(sameCell);
        grid.Upsert(new Body(new Point(10)));
        Assert.Same(sameCell, Assert.Single(grid.GetCandidates(target)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGridIndex(1, 10, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGridIndex(1, 1, int.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGridIndex(11, 1, 1));
    }
}