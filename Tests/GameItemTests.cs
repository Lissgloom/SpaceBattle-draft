using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;
public class GameItemTests
{
    [Fact] public void PropertiesAreIsolated() { var data = new Dictionary<string, object>{{"x",1}}; var a = new GameItem(data); data["x"] = 2; Assert.Equal(1,a.GetProperty("x")); a.SetProperty("x",3); Assert.Equal(3,a.GetProperty("x")); Assert.Throws<KeyNotFoundException>(() => new GameItem().GetProperty("x")); }
    [Fact] public void InvalidArgumentsFail() { Assert.Throws<ArgumentNullException>(()=>new GameItem(null!)); Assert.Throws<ArgumentException>(()=>new GameItem().GetProperty("")); Assert.Throws<ArgumentNullException>(()=>new GameItem().SetProperty("x",null!)); }
}
