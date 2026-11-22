using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;
public class IocTests : IocFixture
{
    [Fact] public void InheritanceAndOverrides() { Ioc.Resolve<ICommand>("IoC.Register","x",(object[] _)=>1).Execute(); var child=Ioc.Resolve<object>("IoC.Scope.Create"); Ioc.Resolve<ICommand>("IoC.Scope.Current.Set",child).Execute(); Assert.Equal(1,Ioc.Resolve<int>("x")); Ioc.Resolve<ICommand>("IoC.Register","x",(object[] _)=>2).Execute(); Assert.Equal(2,Ioc.Resolve<int>("x")); }
    [Fact] public void ThreadScopesAreIndependent() { using var ioc=new Ioc(); ioc.Resolve<ICommand>("IoC.Register","x",(object[] _)=>1).Execute(); Exception? error=null; var thread=new Thread(()=> { try { Assert.Throws<KeyNotFoundException>(()=>ioc.Resolve<int>("x")); ioc.Resolve<ICommand>("IoC.Register","x",(object[] _)=>2).Execute(); Assert.Equal(2,ioc.Resolve<int>("x")); } catch(Exception ex) {error=ex;} }); thread.Start(); thread.Join(); Assert.Null(error); Assert.Equal(1,ioc.Resolve<int>("x")); }
    [Fact] public void MacroHandlesLongSequencesAndNull() { new MacroCommand(Enumerable.Repeat<ICommand>(new EmptyCommand(),100000)).Execute(); Assert.Throws<ArgumentNullException>(()=>new MacroCommand(null!)); }
}
