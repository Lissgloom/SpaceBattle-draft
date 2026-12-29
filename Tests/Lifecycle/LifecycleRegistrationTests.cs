using SpaceBattle.Lib;
using Moq;
using Xunit;
namespace SpaceBattle.Tests;

public class LifecycleRegistrationTests : IocFixture
{
    [Theory]
    [InlineData("Actions.Start", "Adapters.IStartable")]
    [InlineData("Actions.Stop", "Adapters.IStoppable")]
    [InlineData("Commands.Send", "Adapters.ISendable")]
    public void RegistrationsValidateArgumentsBeforeCallingAdapter(string key, string adapter)
    {
        ICommand registrar = key switch
        {
            "Actions.Start" => new RegisterIoCDependencyActionsStartCommand(),
            "Actions.Stop" => new RegisterIoCDependencyActionsStopCommand(),
            _ => new RegisterIoCDependencySendCommand()
        };
        registrar.Execute();
        Assert.Contains(adapter, Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>(key, new GameItem())).Message);
        var calls = 0;
        var error = new InvalidOperationException("Adapter rejected target");
        IoC.Resolve<ICommand>("IoC.Register", adapter, _ => { calls++; throw error; }).Execute();
        foreach (var args in new object[][] { [], [null!], [new GameItem(), new GameItem()] })
            Assert.Contains(key, Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(key, args)).Message);
        Assert.Equal(0, calls);
        Assert.Contains(key, Assert.Throws<InvalidOperationException>(registrar.Execute).Message);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>(key, new GameItem())));
        Assert.Equal(1, calls);
    }
    [Fact] public void CancellationBeforeFirstTickDoesNotRunAction() { var wrapper = new CommandInjectableCommand(); var active = new Mock<ICommand>(); wrapper.Inject(active.Object); wrapper.Inject(new EmptyCommand()); wrapper.Execute(); active.Verify(x => x.Execute(), Times.Never); }

    [Fact]
    public void StopFactoryUsesTheConfiguredRoleForExactlyTheOriginalTarget()
    {
        var target = new GameItem();
        var role = new Mock<IStoppable>();
        IoC.Resolve<ICommand>("IoC.Register", "Adapters.IStoppable", args =>
        {
            Assert.Same(target, Assert.Single(args));
            return role.Object;
        }).Execute();
        new RegisterIoCDependencyActionsStopCommand().Execute();
        Assert.IsType<StopCommand>(IoC.Resolve<ICommand>("Actions.Stop", target)).Execute();
        role.VerifyGet(x => x.ActiveCommand, Times.Once);
    }
}
