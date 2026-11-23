using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;
public class IocTests : IocFixture
{
    [Fact]
    public void CreateScope_WithExplicitParent_InheritsThatParent()
    {
        var parent = Ioc.Resolve<Scope>("IoC.Scope.Current");
        Ioc.Resolve<ICommand>("IoC.Register", "Parent.Value", (object[] _) => 42).Execute();

        var child = Ioc.Resolve<Scope>("IoC.Scope.Create", parent);
        Assert.Same(parent, child.Parent);
        Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", child).Execute();
        Assert.Equal(42, Ioc.Resolve<int>("Parent.Value"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not a scope")]
    public void CreateScope_RejectsInvalidExplicitParent(object? parent)
    {
        Assert.Throws<ArgumentException>(() =>
            Ioc.Resolve<Scope>("IoC.Scope.Create", new object[] { parent! }));
    }

    [Fact]
    public void SetCurrentScope_RejectsMissingOrInvalidScope_WithoutChangingCurrent()
    {
        var previous = Ioc.Resolve<Scope>("IoC.Scope.Current");
        object[][] invalidArguments = [[], [null!], ["not a scope"], [previous, previous]];

        foreach (var arguments in invalidArguments)
        {
            var command = Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", arguments);
            Assert.Throws<ArgumentException>(() => command.Execute());
            Assert.Same(previous, Ioc.Resolve<Scope>("IoC.Scope.Current"));
        }
    }

    [Fact]
    public void Registration_RejectsInvalidArgumentShape()
    {
        Func<object[], object> strategy = _ => 42;
        object[][] invalidArguments =
        [
            [],
            ["Missing.Strategy"],
            [42, strategy],
            [null!, strategy],
            ["Invalid.Strategy", 42],
            ["Null.Strategy", null!]
        ];

        foreach (var arguments in invalidArguments)
        {
            Assert.Throws<ArgumentException>(() =>
                Ioc.Resolve<ICommand>("IoC.Register", arguments));
        }
    }

    [Fact]
    public void DefaultInterfaceRegistrationOverload_ForwardsToParamsOverload()
    {
        IIoc container = new ForwardingIoc(Ioc);

        container.Resolve<ICommand>("IoC.Register", "Default.Overload",
            (object[] args) => (int)args[0] + 1).Execute();

        Assert.Equal(42, container.Resolve<int>("Default.Overload", 41));
    }

    private sealed class ForwardingIoc(IIoc inner) : IIoc
    {
        public T Resolve<T>(string key, params object[] args) => inner.Resolve<T>(key, args);
    }

    [Fact] public void InheritanceAndOverrides() { Ioc.Resolve<ICommand>("IoC.Register","x",(object[] _)=>1).Execute(); var child=Ioc.Resolve<object>("IoC.Scope.Create"); Ioc.Resolve<ICommand>("IoC.Scope.Current.Set",child).Execute(); Assert.Equal(1,Ioc.Resolve<int>("x")); Ioc.Resolve<ICommand>("IoC.Register","x",(object[] _)=>2).Execute(); Assert.Equal(2,Ioc.Resolve<int>("x")); }
    [Fact] public void ThreadScopesAreIndependent() { using var ioc=new Ioc(); ioc.Resolve<ICommand>("IoC.Register","x",(object[] _)=>1).Execute(); Exception? error=null; var thread=new Thread(()=> { try { Assert.Throws<KeyNotFoundException>(()=>ioc.Resolve<int>("x")); ioc.Resolve<ICommand>("IoC.Register","x",(object[] _)=>2).Execute(); Assert.Equal(2,ioc.Resolve<int>("x")); } catch(Exception ex) {error=ex;} }); thread.Start(); thread.Join(); Assert.Null(error); Assert.Equal(1,ioc.Resolve<int>("x")); }
    [Fact] public void MacroHandlesLongSequencesAndNull() { new MacroCommand(Enumerable.Repeat<ICommand>(new EmptyCommand(),100000)).Execute(); Assert.Throws<ArgumentNullException>(()=>new MacroCommand(null!)); }
}
