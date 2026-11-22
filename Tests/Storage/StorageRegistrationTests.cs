using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class StorageRegistrationTests : IocFixture
{
    [Fact] public void StorageRegistersFactoriesAndUsesScopedRepository() { var repository = new InMemoryGameRepository(); Ioc.Resolve<ICommand>("IoC.Register", "Game.Repository.Factory", (object[] _) => repository).Execute(); new RegisterStorageDependenciesCommand(Ioc).Execute(); var entity = new GameItem(); repository.Save("id", entity); Assert.Same(entity, Ioc.Resolve<IGameItem>("Game.Entity.Get", "id")); Assert.Throws<KeyNotFoundException>(() => Ioc.Resolve<ICommand>("Game.Entity.Add", entity)); }
    [Fact] public void CollisionStorageStoresBothKeys() { var storage = new Dictionary<(string, string), CollisionTree>(); var tree = new CollisionTree([]); var context = new Mock<ICollisionStorageEntry>(); context.SetupGet(x => x.FirstForm).Returns("a"); context.SetupGet(x => x.SecondForm).Returns("b"); context.SetupGet(x => x.Tree).Returns(tree); context.SetupGet(x => x.Storage).Returns(storage); new AddToStorageCommand(context.Object).Execute(); Assert.Same(tree, storage[("a", "b")]); Assert.Same(tree, storage[("b", "a")]); }
}
