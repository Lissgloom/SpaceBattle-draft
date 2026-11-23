using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;
public static class ArchitectureContractAssert
{
    public static void GameCommand<T>() where T : ICommand
    {
        var type = typeof(T);
        Assert.EndsWith("Command", type.Name);
        var constructor = Assert.Single(type.GetConstructors());
        Assert.True(Assert.Single(constructor.GetParameters()).ParameterType.IsInterface);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => constructor.Invoke([null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }
}
