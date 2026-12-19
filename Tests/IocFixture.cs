using SpaceBattle.Lib;
namespace SpaceBattle.Tests;
public class IocFixture : IDisposable
{
    private readonly Scope _previous = IoC.Resolve<Scope>("Scopes.Current");
    public IocFixture() => IoC.Resolve<ICommand>("Scopes.Current.Set", new Scope()).Execute();
    public void Dispose() { IoC.Resolve<ICommand>("Scopes.Current.Set", _previous).Execute(); GC.SuppressFinalize(this); }
}
