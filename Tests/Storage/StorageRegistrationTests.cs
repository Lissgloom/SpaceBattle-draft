using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class StorageRegistrationTests : IocFixture
{
    [Fact] public void StorageRegistersFactoriesAndUsesScopedRepository() { var repository = new InMemoryGameRepository(); IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Factory", (object[] _) => repository).Execute(); new RegisterStorageDependenciesCommand().Execute(); var entity = new GameItem(); repository.Save("id", entity); Assert.Same(((IGameEntityReader)repository).Retrieve("id"), IoC.Resolve<IReadOnlyGameItem>("Game.Entity.Get", "id")); Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Game.Entity.Add", entity)); }

    [Fact]
    public void ValidatesArgumentsBeforeResolvingAdapters()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Factory", _ => new InMemoryGameRepository()).Execute();
        new RegisterStorageDependenciesCommand().Execute();
        Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Game.Repository", 1));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Game.Entity.Add"));
        Assert.Throws<ArgumentNullException>(() => IoC.Resolve<object>("Game.Entity.Add", (object)null!));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Game.Entity.Remove", "id", "extra"));
        Assert.Throws<ArgumentNullException>(() => IoC.Resolve<object>("Game.Entity.Get", (object)null!));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Game.Entity.Get", 1));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<object>("Game.Entity.Remove", " "));
    }

    [Fact]
    public void FrozenParentPermitsChildPublicationButNotParentPublication()
    {
        var parent = IoC.Resolve<Scope>("Scopes.Current");
        var repository = new InMemoryGameRepository();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Factory", _ => repository).Execute();
        parent.Freeze();
        var registration = new RegisterStorageDependenciesCommand();
        Assert.Equal("The scope is frozen.", Assert.Throws<InvalidOperationException>(registration.Execute).Message);
        foreach (var key in new[] { "Game.Repository", "Game.Entity.Get", "Game.Entity.Add", "Game.Entity.Remove" })
            Assert.False(parent.ContainsLocalKey(key));
        var child = new Scope(parent);
        new InSeparateScopeCommand(registration, child).Execute();
        Assert.True(child.ContainsLocalKey("Game.Entity.Remove"));
        Assert.Same(parent, IoC.Resolve<Scope>("Scopes.Current"));
    }
}
