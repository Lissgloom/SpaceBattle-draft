using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;
public class GameItemTests
{
    [Fact] public void PropertiesAreIsolated() { var data = new Dictionary<string, object>{{"x",1}}; var a = new GameItem(data); data["x"] = 2; Assert.Equal(1,a.GetProperty("x")); a.SetProperty("x",3); Assert.Equal(3,a.GetProperty("x")); Assert.Throws<KeyNotFoundException>(() => new GameItem().GetProperty("x")); }
    [Fact] public void InvalidArgumentsFail() { Assert.Throws<ArgumentNullException>(()=>new GameItem(null!)); Assert.Throws<ArgumentException>(()=>new GameItem().GetProperty("")); Assert.Throws<ArgumentNullException>(()=>new GameItem().SetProperty("x",null!)); }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void InvalidKeysCannotEnterAnyWriteBoundary(string key)
    {
        var entries = new Dictionary<string, object> { ["x"] = 2, [key] = 3 };
        var item = new GameItem(new Dictionary<string, object> { ["x"] = 1 });
        Assert.Throws<ArgumentException>(() => new GameItem(entries));
        Assert.Throws<ArgumentException>(() => item.SetProperty(key, 3));
        Assert.Throws<ArgumentException>(() => item.Publish(entries));
        Assert.Equal(1, item.GetProperty("x"));
    }

    [Fact]
    public void NullValuesAndNullBatchesAreRejected()
    {
        var entries = new Dictionary<string, object> { ["x"] = 2, ["y"] = null! };
        var item = new GameItem(new Dictionary<string, object> { ["x"] = 1 });
        Assert.Throws<ArgumentNullException>(() => new GameItem(entries));
        Assert.Throws<ArgumentNullException>(() => item.Publish(entries));
        Assert.Throws<ArgumentNullException>(() => item.Publish(null!));
        Assert.Equal(1, item.GetProperty("x"));
    }
}
