namespace SpaceBattle.Lib;

public sealed class RegisterStorageDependenciesCommand : ICommand
{
    public void Execute()
    {
        var repository = IoC.Resolve<IGameRepository>("Game.Repository.Factory");
        IoC.Resolve<ICommand>("IoC.Register", "Game.Repository", _ => repository).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Entity.Get", (object[] args) => IoC.Resolve<IGameEntityReader>("Game.Repository").Retrieve((string)args[0])).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Entity.Add", (object[] args) => new CreateGameEntityCommand(IoC.Resolve<IGameEntityCreate>("Adapters.GameEntityCreate", args))).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Game.Entity.Remove", (object[] args) => new DeleteGameEntityCommand(IoC.Resolve<IGameEntityDelete>("Adapters.GameEntityDelete", args))).Execute();
    }

}
