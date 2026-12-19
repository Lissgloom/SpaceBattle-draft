using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;
public class IocTests : IocFixture
{
    [Fact] public void ScopesInheritOverrideAndRestore()
    {
        var root = IoC.Resolve<Scope>("Scopes.Current");
        IoC.Resolve<ICommand>("IoC.Register", "x", _ => 1).Execute();
        var child = IoC.Resolve<Scope>("Scopes.New", root);
        Assert.Same(root, child.Parent);
        new InSeparateScopeCommand(new ActionCommand(() => {
            Assert.Equal(1, IoC.Resolve<int>("x"));
            IoC.Resolve<ICommand>("IoC.Register", "x", _ => 2).Execute();
            Assert.Equal(2, IoC.Resolve<int>("x"));
        }), child).Execute();
        Assert.Equal(1, IoC.Resolve<int>("x"));
    }
    [Fact] public void InvalidArgumentsDoNotChangeScope()
    {
        var root = IoC.Resolve<Scope>("Scopes.Current");
        foreach (var args in new object[][] { [null!], [42], [root, root] })
            Assert.Throws<ArgumentException>(() => IoC.Resolve<Scope>("Scopes.New", args));
        foreach (var args in new object[][] { [], [null!], [42], [root, root] })
            Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Scopes.Current.Set", args).Execute());
        foreach (var args in new object[][] { [], ["x"], [42, 42], ["x", 42], ["", new Func<object[], object>(_ => 1)] })
            Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("IoC.Register", args));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<int>(" "));
        Assert.Throws<ArgumentNullException>(() => IoC.Resolve<int>("x", (object[])null!));
        Assert.Same(root, IoC.Resolve<Scope>("Scopes.Current"));
    }
    [Fact] public void BothRegistrationFormsUseTheScopeAtExecution()
    {
        var single = IoC.Resolve<ICommand>("IoC.Register", "x", _ => 42);
        var batch = new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>> { ["y"] = _ => 43 });
        var child = new Scope();
        new InSeparateScopeCommand(new MacroCommand([single, batch]), child).Execute();
        var root = IoC.Resolve<Scope>("Scopes.Current");
        Assert.False(root.ContainsLocalKey("x"));
        Assert.False(root.ContainsLocalKey("y"));
        Assert.True(child.ContainsLocalKey("x"));
        Assert.True(child.ContainsLocalKey("y"));
    }

    [Fact] public void ThreadsAreIsolated()
    {
        var root = IoC.Resolve<Scope>("Scopes.Current");
        IoC.Resolve<ICommand>("IoC.Register", "x", _ => 42).Execute();
        Assert.Equal(42, IoC.Resolve<int>("x"));
        Exception? error = null;
        var thread = new Thread(() => {
            try {
                Assert.NotSame(root, IoC.Resolve<Scope>("Scopes.Current"));
                Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<int>("x"));
                IoC.Resolve<ICommand>("IoC.Register", "x", _ => 7).Execute();
                Assert.Equal(7, IoC.Resolve<int>("x"));
            } catch (Exception ex) { error = ex; }
        }) { IsBackground = true };
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(5)), "The isolated IoC worker did not complete within five seconds.");
        Assert.Null(error);
        Assert.Equal(42, IoC.Resolve<int>("x"));
    }
}
