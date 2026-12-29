using Moq;
using SpaceBattle.Lib;
using Xunit;
namespace SpaceBattle.Tests;

public class StorageLifetimeTests : IocFixture
{
    [Fact] public void RepositoryFactoryRunsOncePerRegistrationInGameScope()
    {
        int calls = 0;
        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Factory", _ => { calls++; return new InMemoryGameRepository(); }).Execute();
        IGameRepository? first = null;
        var root = IoC.Resolve<Scope>("Scopes.Current");
        foreach (var scope in new[] { new Scope(root), new Scope(root) })
            new InSeparateScopeCommand(new ActionCommand(() => {
                new RegisterStorageDependenciesCommand().Execute();
                var repository = IoC.Resolve<IGameRepository>("Game.Repository");
                Assert.Same(repository, IoC.Resolve<IGameRepository>("Game.Repository"));
                if (first is null) first = repository; else Assert.NotSame(first, repository);
            }), scope).Execute();
        Assert.Equal(2, calls);
    }

    [Fact] public void RepositorySupportsConcurrentIndependentItems()
    {
        var repository = new InMemoryGameRepository();
        Parallel.For(0, 1000, i => { var item = new GameItem(); repository.Save(i.ToString(), item); Assert.Same(item, repository.Retrieve(i.ToString())); repository.Remove(i.ToString()); });
    }

    [Fact] public void FactoryCommandsUseNarrowContexts()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Factory", _ => new InMemoryGameRepository()).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.GameEntityCreate", _ => new Mock<IGameEntityCreate>().Object).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.GameEntityDelete", _ => new Mock<IGameEntityDelete>().Object).Execute();
        new RegisterStorageDependenciesCommand().Execute();
        Assert.IsType<CreateGameEntityCommand>(IoC.Resolve<ICommand>("Game.Entity.Add", new GameItem()));
        Assert.IsType<DeleteGameEntityCommand>(IoC.Resolve<ICommand>("Game.Entity.Remove", "id"));
    }
}