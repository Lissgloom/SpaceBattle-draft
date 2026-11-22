namespace SpaceBattle.Lib;

public sealed class RegisterStorageDependenciesCommand : ICommand
{
    private readonly IIoc Ioc;
    public RegisterStorageDependenciesCommand(IIoc ioc) { ArgumentNullException.ThrowIfNull(ioc); Ioc = ioc; }
    public void Execute()
    {
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Repository", (object[] args) => Ioc.Resolve<IGameRepository>("Game.Repository.Factory")).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Entity.Get", (object[] args) => Ioc.Resolve<IGameRepository>("Game.Repository").Retrieve((string)args[0])).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Entity.Add", (object[] args) => new CreateGameEntityCommand(Ioc.Resolve<IGameEntityCreate>("Adapters.GameEntityCreate", args))).Execute();
        Ioc.Resolve<ICommand>("IoC.Register", "Game.Entity.Remove", (object[] args) => new DeleteGameEntityCommand(Ioc.Resolve<IGameEntityDelete>("Adapters.GameEntityDelete", args))).Execute();
    }

}
