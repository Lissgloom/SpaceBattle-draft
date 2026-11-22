using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;
public class IocFixture : IDisposable
{
    protected Ioc Ioc { get; } = new();
    private readonly object _previous;
    public IocFixture() { _previous = Ioc.Resolve<object>("IoC.Scope.Current"); var scope = Ioc.Resolve<object>("IoC.Scope.Create"); Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", scope).Execute(); }
    public void Dispose() { Ioc.Resolve<ICommand>("IoC.Scope.Current.Set", _previous).Execute(); Ioc.Dispose(); GC.SuppressFinalize(this); }
}
