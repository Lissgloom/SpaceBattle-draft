using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class CollisionDimensionTests
{
    private static IReadOnlyCollection<CollisionState> Generate(Point[] first, Point[] second, CollisionState state)
    {
        IReadOnlyCollection<CollisionState> result = [];
        var context = new Mock<ICollisionInfoCreatable>();
        context.SetupGet(x => x.FirstPoints).Returns(first);
        context.SetupGet(x => x.SecondPoints).Returns(second);
        context.SetupGet(x => x.Candidates).Returns([state]);
        context.SetupSet(x => x.RelativeStates = It.IsAny<IReadOnlyCollection<CollisionState>>()).Callback<IReadOnlyCollection<CollisionState>>(x => result = x);
        new CreateCollisionInfoCommand(context.Object).Execute();
        return result;
    }

    [Fact] public void StateCopiesCoordinatesAndComparesAllDimensions()
    {
        long[] positions = [1, 2, 3];
        var state = new CollisionState(positions, [4, 5, 6]); positions[0] = 99;
        var same = new CollisionState([1, 2, 3], [4, 5, 6]);
        Assert.Equal(same, state); Assert.True(state.Equals((object)same));
        Assert.Equal(same.GetHashCode(), state.GetHashCode());
        Assert.False(state.Equals(null)); Assert.False(state.Equals("not state"));
        Assert.NotEqual(state, new CollisionState([1, 2, 4], [4, 5, 6]));
        Assert.NotEqual(state, new CollisionState([1, 2, 3], [4, 5, 7]));
        Assert.Throws<ArgumentException>(() => new CollisionState([], []));
        Assert.Throws<ArgumentException>(() => new CollisionState([1], [1, 2]));
        var tree = new CollisionTree([]); tree.Add(state);
        Assert.True(tree.Contains(same));
    }

    [Theory] [InlineData(int.MinValue)] [InlineData(int.MaxValue)]
    public void ExtremeVelocityDoesNotOverflowOrIterateBillionsOfTicks(int velocity)
    {
        var state = new CollisionState([0, 0, 0], [velocity, 0, 0]);
        Assert.Single(Generate([new Point(velocity, 0, 0)], [new Point(0, 0, 0)], state));
        Assert.Empty(Generate([new Point(0, 0, 1)], [new Point(0, 0, 0)], state));
    }

    [Fact] public void NDimensionalSamplingMatchesBruteForce()
    {
        var random = new Random(12345);
        for (int test = 0; test < 1000; test++)
        {
            int n = random.Next(1, 6);
            var a = Enumerable.Range(0, n).Select(_ => random.Next(-3, 4)).ToArray();
            var b = Enumerable.Range(0, n).Select(_ => random.Next(-3, 4)).ToArray();
            var position = Enumerable.Range(0, n).Select(_ => (long)random.Next(-2, 3)).ToArray();
            var velocity = Enumerable.Range(0, n).Select(_ => (long)random.Next(-3, 4)).ToArray();
            long steps = velocity.Max(x => Math.Abs(x));
            bool expected = Enumerable.Range(0, (int)steps + 1).Any(t => Enumerable.Range(0, n).All(i =>
                b[i] + position[i] + (steps == 0 ? 0 : Math.Round((decimal)velocity[i] * t / steps)) == a[i]));
            Assert.Equal(expected, Generate([new Point(a)], [new Point(b)], new CollisionState(position, velocity)).Count == 1);
        }
        Assert.Single(Generate([new Point(0)], [new Point(0)], new CollisionState([0], [0])));
        Assert.Empty(Generate([new Point(0)], [new Point(1)], new CollisionState([0], [0])));
        Assert.Throws<ArgumentOutOfRangeException>(() => Generate([new Point(0)], [new Point(0)], new CollisionState([0], [(long)int.MaxValue + 1])));
    }

    [Fact] public void MidpointRoundedToEvenRejectsCandidateAtIntervalBoundary()
    {
        // X constrains the only candidate to tick 2 of 4. Y is then 0.5,
        // which rounds to 0, not the requested odd coordinate 1.
        var state = new CollisionState([0, 0], [4, 1]);
        Assert.Empty(Generate([new Point(2, 1)], [new Point(0, 0)], state));
        Assert.Single(Generate([new Point(2, 0)], [new Point(0, 0)], state));
    }

    [Fact] public void ThreeDimensionalCheckUsesLongDifference()
    {
        var first = new Mock<ICollisionObject>(); var second = new Mock<ICollisionObject>();
        first.SetupGet(x => x.Form).Returns("a"); second.SetupGet(x => x.Form).Returns("b");
        first.SetupGet(x => x.Position).Returns(new Point(int.MinValue, 0, 0));
        second.SetupGet(x => x.Position).Returns(new Point(int.MaxValue, 0, 1));
        first.SetupGet(x => x.Velocity).Returns(new Vector(int.MinValue, 0, 0));
        second.SetupGet(x => x.Velocity).Returns(new Vector(int.MaxValue, 0, 0));
        var tree = new CollisionTree([]);
        tree.Add(new CollisionState([4294967295, 0, 1], [4294967295, 0, 0]));
        var context = new Mock<ICollisionCheckable>();
        context.SetupGet(x => x.Target).Returns(first.Object);
        context.SetupGet(x => x.Others).Returns([second.Object]);
        context.SetupGet(x => x.Storage).Returns(new Dictionary<(string, string), CollisionTree> { [("a", "b")] = tree });
        new CheckCollisionsCommand(context.Object).Execute();
        context.VerifySet(x => x.HasCollision = true, Times.Once);
    }

    [Theory] [InlineData("1,2,3")] [InlineData("1,2,3,4,5")] [InlineData("")]
    public void MalformedFieldCountThrowsWithoutPublishing(string line)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".txt");
        try
        {
            File.WriteAllText(path, line + "\n");
            var context = new Mock<ICollisionFileReadable>();
            context.SetupGet(x => x.FilePath).Returns(path);
            Assert.Throws<FormatException>(() => new ReadCollisionInfoFileCommand(context.Object).Execute());
            context.VerifySet(x => x.Quads = It.IsAny<IEnumerable<(int, int, int, int)>>(), Times.Never);
        }
        finally { File.Delete(path); }
    }
}