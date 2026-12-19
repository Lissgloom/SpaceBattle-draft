using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class VectorTests
{
    [Theory]
    [InlineData(int.MaxValue, 1)]
    [InlineData(int.MinValue, -1)]
    public void AdditionOutsideIntRangeThrows(int coordinate, int delta)
    {
        Assert.Throws<OverflowException>(() => new Vector(0, coordinate) + new Vector(0, delta));
    }
    [Fact]
    public void Vector_SupportsAnyDimension()
    {
        var v = new Vector(1, 2, 3, 4, 5);
        Assert.Equal(5, v.Dimension);
        Assert.Equal(3, v[2]);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenNullOrEmpty()
    {
        Assert.Throws<ArgumentNullException>(() => new Vector(null!));
        Assert.Throws<ArgumentException>(() => new Vector());
    }

    [Fact]
    public void Constructor_ShouldDefensivelyCopyCoordinates()
    {
        var coords = new[] { 1, 2 };
        var v = new Vector(coords);
        coords[0] = 99;

        Assert.Equal(new Vector(1, 2), v);
    }

    [Fact]
    public void Addition_ValidVectors_ReturnsCorrectSum()
    {
        var v1 = new Vector(1, -1, 2);
        var v2 = new Vector(-1, 1, -2);

        Assert.Equal(new Vector(0, 0, 0), v1 + v2);
    }

    [Fact]
    public void Addition_DifferentDimensions_ThrowsArgumentException()
    {
        var v1 = new Vector(1, 2, 3);
        var v2 = new Vector(1, 2);

        Assert.Throws<ArgumentException>(() => _ = v1 + v2);
        Assert.Throws<ArgumentException>(() => _ = v2 + v1);
    }

    [Fact]
    public void Addition_NullOperand_ThrowsArgumentNullException()
    {
        var v = new Vector(1, 2);

        Assert.Throws<ArgumentNullException>(() => _ = v + null!);
        Assert.Throws<ArgumentNullException>(() => _ = null! + v);
    }

    [Fact]
    public void Equality_ShouldCompareByCoordinates()
    {
        var v1 = new Vector(1, 2);
        var v2 = new Vector(1, 2);
        var v3 = new Vector(2, 3);
        var v4 = new Vector(1, 2, 3);

        Assert.True(v1.Equals(v2));
        Assert.True(v1 == v2);
        Assert.False(v1.Equals(v3));
        Assert.True(v1 != v3);
        Assert.False(v1.Equals(v4));
        Assert.False(v1.Equals(null));
        Assert.False(v1.Equals("not a vector"));
    }

    [Fact]
    public void EqualityOperators_ShouldHandleNull()
    {
        var v = new Vector(1, 2);

        Assert.False((Vector?)null == v);
        Assert.False(v == (Vector?)null);
        Assert.True((Vector?)null != v);
        Assert.True(v != (Vector?)null);
        Assert.True((Vector?)null == (Vector?)null);
    }

    [Fact]
    public void GetHashCode_SameCoordinates_HasSameHashCode()
    {
        var v1 = new Vector(5, 10);
        var v2 = new Vector(5, 10);

        Assert.Equal(v1.GetHashCode(), v2.GetHashCode());
    }
}
