using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class StorageRegistrationTests : IocFixture
{
    [Fact] public void StorageRegistersFactoriesAndUsesScopedRepository() { var repository = new InMemoryGameRepository(); IoC.Resolve<ICommand>("IoC.Register", "Game.Repository.Factory", (object[] _) => repository).Execute(); new RegisterStorageDependenciesCommand().Execute(); var entity = new GameItem(); repository.Save("id", entity); Assert.Same(entity, IoC.Resolve<IGameItem>("Game.Entity.Get", "id")); Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Game.Entity.Add", entity)); }
}
