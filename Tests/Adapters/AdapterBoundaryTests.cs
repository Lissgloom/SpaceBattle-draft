using System.Reflection;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class AdapterBoundaryTests : IocFixture
{
    public interface IEvents
    {
        event Action Changed;
    }

    private sealed class ProxyProbe : IoCAdapterProxy<IMoving>
    {
        public object? Call(MethodInfo? method, object?[]? args) => Invoke(method, args);
    }

    [Fact]
    public void FactoryRejectsConcreteClassType()
    {
        var error = Assert.Throws<TypeInitializationException>(() => new DynamicAdapterFactory<GameItem>(Ioc));
        Assert.IsType<InvalidOperationException>(error.InnerException);
    }

    [Fact]
    public void RequireItemRejectsWrongTypeAndExtraArguments()
    {
        Assert.Throws<ArgumentException>(() => CommandRegistrationDescriptor.RequireItem([new object()]));
        Assert.Throws<ArgumentException>(() => CommandRegistrationDescriptor.RequireItem([new GameItem(), new GameItem()]));
    }

    [Fact]
    public void ProxyRejectsMissingMethodMalformedSetterAndEvents()
    {
        var probe = new ProxyProbe();
        Assert.Throws<ArgumentNullException>(() => probe.Call(null, null));
        var setter = typeof(IMoving).GetProperty(nameof(IMoving.Position))!.SetMethod!;
        Assert.Throws<ArgumentException>(() => probe.Call(setter, null));
        Assert.Throws<ArgumentException>(() => probe.Call(setter, []));
        Assert.Throws<ArgumentException>(() => probe.Call(setter, [new Point(0, 0), new Point(1, 1)]));
        Assert.Throws<NotSupportedException>(() => probe.Call(typeof(IEvents).GetEvent(nameof(IEvents.Changed))!.AddMethod, [new Action(() => { })]));
    }
}