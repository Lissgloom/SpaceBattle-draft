using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;
public class DependencyRegistrationCommandTests : IocFixture
{
    [Fact] public void DependenciesStayInChildScope() { var root = IoC.Resolve<object>("Scopes.Current"); var child = IoC.Resolve<object>("Scopes.New"); var command = new DependencyRegistrationCommand(new Dictionary<string,Func<object[],object>>{{"answer",_=>42}}); new InSeparateScopeCommand(command,child).Execute(); Assert.Throws<KeyNotFoundException>(()=>IoC.Resolve<int>("answer")); IoC.Resolve<ICommand>("Scopes.Current.Set",child).Execute(); Assert.Equal(42,IoC.Resolve<int>("answer")); IoC.Resolve<ICommand>("Scopes.Current.Set",root).Execute(); }
    [Fact] public void RejectsNull() { Assert.Throws<ArgumentNullException>(()=>new DependencyRegistrationCommand(null!)); }

    [Theory]
    [InlineData("IoC.Register")]
    [InlineData("Scopes.Current")]
    [InlineData("Scopes.New")]
    [InlineData("Scopes.Current.Set")]
    public void ReservedRegistrationKeysAreRejectedWithoutPublishingAnyEntry(string key)
    {
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        Assert.Contains(key, Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("IoC.Register", key, _ => 1)).Message);
        var entries = new Dictionary<string, Func<object[], object>> { ["valid"] = _ => 2, [key] = _ => 1 };
        Assert.Contains(key, Assert.Throws<ArgumentException>(() => new DependencyRegistrationCommand(entries).Execute()).Message);
        Assert.False(scope.ContainsLocalKey("valid"));
        Assert.False(scope.ContainsLocalKey(key));
    }

    [Fact]
    public void SnapshotsAndValidatesStrategiesBeforeExecution()
    {
        var dependencies = new Dictionary<string, Func<object[], object>> { ["x"] = _ => 1 };
        var command = new DependencyRegistrationCommand(dependencies);
        dependencies["x"] = _ => 2;
        dependencies["y"] = _ => 3;
        command.Execute();

        Assert.Equal(1, IoC.Resolve<int>("x"));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<int>("y"));
        dependencies["y"] = null!;
        Assert.Throws<ArgumentNullException>(() => new DependencyRegistrationCommand(dependencies));
        dependencies["y"] = _ => 3;
        dependencies[" "] = _ => 4;
        Assert.Throws<ArgumentException>(() => new DependencyRegistrationCommand(dependencies));
    }

    [Fact]
    public void ConflictingBatchPublishesNothing()
    {
        IoC.Resolve<ICommand>("IoC.Register", "existing", _ => 1).Execute();
        var batch = new Dictionary<string, Func<object[], object>>
        {
            ["new"] = _ => 2,
            ["existing"] = _ => 3
        };

        Assert.Throws<InvalidOperationException>(() => new DependencyRegistrationCommand(batch, rejectExisting: true).Execute());
        Assert.Equal(1, IoC.Resolve<int>("existing"));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<int>("new"));

        new DependencyRegistrationCommand(batch).Execute();
        Assert.Equal(2, IoC.Resolve<int>("new"));
        Assert.Equal(3, IoC.Resolve<int>("existing"));
        new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>> { ["other"] = _ => 4 },
            rejectExisting: true).Execute();
        Assert.Equal(4, IoC.Resolve<int>("other"));
    }
}
