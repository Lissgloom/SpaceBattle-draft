using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;
public class DependencyRegistrationCommandTests : IocFixture
{
    [Fact] public void DependenciesStayInChildScope() { var root = IoC.Resolve<object>("Scopes.Current"); var child = IoC.Resolve<object>("Scopes.New"); var command = new DependencyRegistrationCommand(new Dictionary<string,Func<object[],object>>{{"answer",_=>42}}); new InSeparateScopeCommand(command,child).Execute(); Assert.Throws<KeyNotFoundException>(()=>IoC.Resolve<int>("answer")); IoC.Resolve<ICommand>("Scopes.Current.Set",child).Execute(); Assert.Equal(42,IoC.Resolve<int>("answer")); IoC.Resolve<ICommand>("Scopes.Current.Set",root).Execute(); }
    [Fact] public void RejectsNull() { Assert.Throws<ArgumentNullException>(()=>new DependencyRegistrationCommand(null!)); }
}
