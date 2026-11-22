using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class LifecycleRegistrationTests : IocFixture
{
    [Theory][InlineData("Start")][InlineData("Stop")] public void RegistrationsValidateArguments(string action) { if (action == "Start") new RegisterIoCDependencyActionsStartCommand(Ioc).Execute(); else new RegisterIoCDependencyActionsStopCommand(Ioc).Execute(); Assert.Throws<ArgumentException>(() => Ioc.Resolve<ICommand>("Actions." + action)); Assert.Throws<KeyNotFoundException>(() => Ioc.Resolve<ICommand>("Actions." + action, new GameItem())); }
    [Fact] public void CancellationBeforeFirstTickDoesNotRunAction() { var wrapper = new CommandInjectableCommand(); var active = new Mock<ICommand>(); wrapper.Inject(active.Object); wrapper.Inject(new EmptyCommand()); wrapper.Execute(); active.Verify(x => x.Execute(), Times.Never); }
}
