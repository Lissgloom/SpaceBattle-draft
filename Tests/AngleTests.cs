using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class AngleTests
{
    [Fact]
    public void Addition_ShouldWrapAround()
    {
        var a = new Angle(5);
        var b = new Angle(7);
        var result = a + b;

        Assert.Equal(4, result.Numerator);
        Assert.Equal(Angle.DefaultDenominator, result.Denominator);
    }

    [Fact]
    public void Addition_ShouldThrow_WhenDenominatorsDiffer()
    {
        var a = new Angle(1, 8);
        var b = new Angle(1, 16);

        Assert.Throws<ArgumentException>(() => _ = a + b);
    }

    [Fact]
    public void Addition_ShouldThrow_WhenOperandIsNull()
    {
        var a = new Angle(1);

        Assert.Throws<ArgumentNullException>(() => _ = a + null!);
        Assert.Throws<ArgumentNullException>(() => _ = null! + a);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-8)]
    public void Constructor_ShouldThrow_WhenDenominatorIsNotPositive(int denominator)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Angle(1, denominator));
    }

    [Fact]
    public void Constructor_ShouldHandleNegativeAngles()
    {
        var a = new Angle(-1);
        Assert.Equal(7, a.Numerator);
    }

    [Fact]
    public void Equals_ShouldBeTrue_ForEquivalentAngles()
    {
        var a = new Angle(15);
        var b = new Angle(23);

        Assert.True(a.Equals(b));
        Assert.True(a == b);
    }

    [Fact]
    public void Equals_ShouldBeFalse_ForDifferentAnglesOrDenominators()
    {
        var a = new Angle(1, 8);
        var b = new Angle(2, 8);
        var c = new Angle(2, 16);

        Assert.False(a.Equals(b));
        Assert.False(a.Equals(c));
        Assert.True(a != b);
    }

    [Fact]
    public void Equals_ShouldBeFalse_ForNullOrDifferentType()
    {
        var a = new Angle(1);

        Assert.False(a.Equals(null));
        Assert.False(a.Equals("not an angle"));
    }

    [Fact]
    public void EqualityOperators_ShouldHandleNull()
    {
        var a = new Angle(1);

        Assert.False(a == null);
        Assert.False(null == a);
        Assert.True(a != null);
        Assert.True(null != a);
        Assert.True((Angle?)null == (Angle?)null);
    }

    [Fact]
    public void GetHashCode_ShouldBeConsistent()
    {
        var a = new Angle(5);
        Assert.Equal(new Angle(13).GetHashCode(), a.GetHashCode());
    }

    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(2, 0, 1)]
    [InlineData(4, -1, 0)]
    public void TrigonometricFunctionsAcceptAngleDirectly(int numerator, double cosine, double sine)
    {
        var angle = new Angle(numerator, 8);
        Assert.Equal(cosine, Math.Cos(angle), 14);
        Assert.Equal(sine, Math.Sin(angle), 14);
    }

    [Fact]
    public void ImplicitDoubleConversion_ShouldThrow_WhenAngleIsNull()
    {
        Angle? a = null;
        Assert.Throws<ArgumentNullException>(() => { double _ = a!; });
    }
}
