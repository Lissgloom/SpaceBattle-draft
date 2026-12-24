using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class AdapterAttributeTests : IocFixture
{
    [Adapter(typeof(IMoving), nameof(IMoving.Velocity), typeof(AdapterAttributeTests), nameof(ReadVelocity))]
    public interface IAnnotatedMotion : IMoving;

    public static Vector ReadVelocity(IGameItem item) => IoC.Resolve<Vector>("Motion.Velocity", item);
    public static int WrongReturn(IGameItem item) => 0;

    [Fact]
    public void AttributeOverridesDefaultGetterOnDictionaryInFrozenScope()
    {
        Bind("Properties.Velocity", _ => throw new InvalidOperationException("Default getter must not run."));
        Bind("Motion.Velocity", args => ((IGameItem)args[0]).GetProperty("delta"));
        Bind("Properties.Position", args => ((IGameItem)args[0]).GetProperty("Position"));
        Bind("Properties.Position.Set", args => new ActionCommand(() => ((IGameItem)args[0]).SetProperty("Position", args[1])));
        var descriptor = new CommandRegistrationDescriptor(typeof(AttributedTestCommand), typeof(IAnnotatedMotion));
        new RegisterIoCDependencyAutoAdapterCommand([]).Register([descriptor]);
        IoC.Resolve<Scope>("Scopes.Current").Freeze();
        var properties = new Dictionary<string, object> { ["Position"] = new Point(12, 5), ["delta"] = new Vector(-4, 1) };
        IoC.Resolve<ICommand>(descriptor.CommandDependencyName, properties).Execute();
        Assert.Equal(new Point(8, 6), properties["Position"]);
    }

    [Adapter(typeof(IMoving), "Missing", typeof(AdapterAttributeTests), nameof(ReadVelocity))]
    public interface IMissingProperty : IMoving;

    [Adapter(typeof(IRotating), nameof(IRotating.Angle), typeof(AdapterAttributeTests), nameof(ReadVelocity))]
    public interface IForeignProperty : IMoving;

    [Adapter(typeof(IMoving), nameof(IMoving.Velocity), typeof(AdapterAttributeTests), "Missing")]
    public interface IMissingMethod : IMoving;

    [Adapter(typeof(IMoving), nameof(IMoving.Velocity), typeof(AdapterAttributeTests), nameof(WrongReturn))]
    public interface IWrongReturn : IMoving;

    [Adapter(typeof(IMoving), nameof(IMoving.Velocity), typeof(AdapterAttributeTests), nameof(ReadVelocity))]
    public interface IDuplicateGetter : IAnnotatedMotion;

    [Theory]
    [InlineData(typeof(IMissingProperty))]
    [InlineData(typeof(IForeignProperty))]
    [InlineData(typeof(IMissingMethod))]
    [InlineData(typeof(IWrongReturn))]
    [InlineData(typeof(IDuplicateGetter))]
    public void InvalidAttributeRejectsTheEntireBatch(Type role)
    {
        var good = new CommandRegistrationDescriptor(typeof(AttributedTestCommand), typeof(IAnnotatedMotion));
        var bad = new CommandRegistrationDescriptor(typeof(AttributedTestCommand), role);
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() =>
            new RegisterIoCDependencyAutoAdapterCommand([]).Register([good, bad]));
        Assert.IsType<ArgumentException>(error.InnerException);
        Assert.False(IoC.Resolve<Scope>("Scopes.Current").ContainsLocalKey(good.CommandDependencyName));
    }

    private static void Bind(string key, Func<object[], object> strategy) =>
        IoC.Resolve<ICommand>("IoC.Register", key, strategy).Execute();
}

public sealed class AttributedTestCommand(AdapterAttributeTests.IAnnotatedMotion motion) : ICommand
{
    public void Execute() => motion.Position += motion.Velocity;
}