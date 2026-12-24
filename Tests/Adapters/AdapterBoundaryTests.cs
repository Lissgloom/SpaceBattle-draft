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
        var error = Assert.Throws<TypeInitializationException>(() => new DynamicAdapterFactory<GameItem>());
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
        Assert.Throws<InvalidOperationException>(() => probe.Call(setter, [new Point(0, 0)]));
        Assert.Throws<NotSupportedException>(() => probe.Call(typeof(IEvents).GetEvent(nameof(IEvents.Changed))!.AddMethod, [new Action(() => { })]));
    }

    public interface IWriteOnly { int Value { set; } }
    public interface IDerivedWriter : IWriteOnly;

    [Fact]
    public void InheritedSetterUsesTheItemBoundToEachProxy()
    {
        var factory = new DynamicAdapterFactory<IDerivedWriter>();
        var first = new GameItem();
        var second = new GameItem();
        IoC.Resolve<ICommand>("IoC.Register", "Properties.Value.Set", args =>
            new ActionCommand(() => ((IGameItem)args[0]).SetProperty("Value", args[1]))).Execute();
        var a = factory.Create(first);
        var b = factory.Create(second);
        a.Value = 4;
        b.Value = 7;
        Assert.Equal(4, first.GetProperty("Value"));
        Assert.Equal(7, second.GetProperty("Value"));
    }

    public interface IInheritedEvent : IEvents;
    public interface IIndexer { int this[int index] { get; } }
    public interface IRefProperty { ref int Value { get; } }
    public interface ISpanProperty { Span<int> Value { get; } }
    public interface IStaticProperty { static int Value => 1; }
    public interface IPrivateProperty { private int Value => 1; }

    [Fact]
    public void FactoryRejectsUnsupportedPropertyShapesAndInheritedEvents()
    {
        Reject<IInheritedEvent>();
        Reject<IIndexer>();
        Reject<IRefProperty>();
        Reject<ISpanProperty>();
        Reject<IStaticProperty>();
        Reject<IPrivateProperty>();

        static void Reject<T>() where T : class
        {
            var error = Assert.Throws<TypeInitializationException>(() => new DynamicAdapterFactory<T>());
            Assert.IsType<NotSupportedException>(error.InnerException);
        }
    }
}