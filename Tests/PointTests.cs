using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class PointTests
{
    [Theory]
    [InlineData(int.MaxValue, 1)]
    [InlineData(int.MinValue, -1)]
    public void AddingVectorOutsideIntRangeThrows(int coordinate, int delta)
    {
        Assert.Throws<OverflowException>(() => new Point(0, coordinate) + new Vector(0, delta));
    }

    [Theory]
    [InlineData(int.MaxValue, -1)]
    [InlineData(int.MinValue, 1)]
    public void SubtractingPointsOutsideIntRangeThrows(int coordinate, int subtrahend)
    {
        Assert.Throws<OverflowException>(() => new Point(0, coordinate) - new Point(0, subtrahend));
    }
    [Fact]
    public void Indexer_ReturnsCoordinatesFromDefensiveCopy_AndRejectsInvalidIndex()
    {
        int[] coordinates = [12, -5];
        var point = new Point(coordinates);
        coordinates[0] = 99;

        Assert.Equal(12, point[0]);
        Assert.Equal(-5, point[1]);
        Assert.Throws<IndexOutOfRangeException>(() => _ = point[-1]);
        Assert.Throws<IndexOutOfRangeException>(() => _ = point[2]);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenNullOrEmpty()
    {
        Assert.Throws<ArgumentNullException>(() => new Point(null!));
        Assert.Throws<ArgumentException>(() => new Point());
    }

    [Fact]
    public void AdditionWithVector_ReturnsShiftedPoint()
    {
        var p = new Point(12, 5);
        var v = new Vector(-4, 1);

        Assert.Equal(new Point(8, 6), p + v);
    }

    [Fact]
    public void AdditionWithVector_DifferentDimensions_ThrowsArgumentException()
    {
        var p = new Point(1, 2);
        var v = new Vector(1, 2, 3);

        Assert.Throws<ArgumentException>(() => _ = p + v);
    }

    [Fact]
    public void AdditionWithVector_NullOperand_ThrowsArgumentNullException()
    {
        var p = new Point(1, 2);
        var v = new Vector(1, 2);

        Assert.Throws<ArgumentNullException>(() => _ = p + null!);
        Assert.Throws<ArgumentNullException>(() => _ = null! + v);
    }

    [Fact]
    public void Subtraction_ReturnsDeltaVector()
    {
        var p1 = new Point(10, 7);
        var p2 = new Point(3, 2);

        Assert.Equal(new Vector(7, 5), p1 - p2);
    }

    [Fact]
    public void Subtraction_DifferentDimensions_ThrowsArgumentException()
    {
        var p1 = new Point(1, 2);
        var p2 = new Point(1, 2, 3);

        Assert.Throws<ArgumentException>(() => _ = p1 - p2);
    }

    [Fact]
    public void Equality_ShouldCompareByCoordinates()
    {
        var p1 = new Point(1, 2);
        var p2 = new Point(1, 2);
        var p3 = new Point(2, 3);

        Assert.True(p1.Equals(p2));
        Assert.True(p1 == p2);
        Assert.True(p1 != p3);
        Assert.Equal(p1.GetHashCode(), p2.GetHashCode());
        Assert.False(p1.Equals(null));
        Assert.False(p1.Equals("not a point"));
    }
}
