using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;
public class DependencyRegistrationCommandTests : IocFixture
{
    [Fact] public void DependenciesStayInChildScope() { var root = Ioc.Resolve<object>("IoC.Scope.Current"); var child = Ioc.Resolve<object>("IoC.Scope.Create"); var command = new DependencyRegistrationCommand(Ioc,new Dictionary<string,Func<object[],object>>{{"answer",_=>42}}); new InSeparateScopeCommand(command,child,Ioc).Execute(); Assert.Throws<KeyNotFoundException>(()=>Ioc.Resolve<int>("answer")); Ioc.Resolve<ICommand>("IoC.Scope.Current.Set",child).Execute(); Assert.Equal(42,Ioc.Resolve<int>("answer")); Ioc.Resolve<ICommand>("IoC.Scope.Current.Set",root).Execute(); }
    [Fact] public void RejectsNull() { Assert.Throws<ArgumentNullException>(()=>new DependencyRegistrationCommand(null!,new Dictionary<string,Func<object[],object>>())); Assert.Throws<ArgumentNullException>(()=>new DependencyRegistrationCommand(Ioc,null!)); }
}
