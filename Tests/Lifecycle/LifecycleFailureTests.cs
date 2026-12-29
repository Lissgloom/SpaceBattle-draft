using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class LifecycleFailureTests
{
    [Fact]
    public void FailureOfCompletionAlonePropagatesUnchanged()
    {
        var cleanup = new IOException("completion");
        var proxy = new CommandInjectableCommand();
        var repeat = new RepeaterCommand(new EmptyCommand(), Mock.Of<ICommandReceiver>(), proxy, 1);
        proxy.Inject(repeat);
        ((IQueuedLifecycle)repeat).Bind(proxy, () => throw cleanup);
        Assert.Same(cleanup, Assert.Throws<IOException>(proxy.Execute));
    }

    [Fact]
    public void ProxyChainCannotLoopBack()
    {
        var first = new CommandInjectableCommand();
        var second = new CommandInjectableCommand();
        var third = new CommandInjectableCommand();
        first.Inject(second);
        second.Inject(third);
        Assert.Throws<ArgumentException>(() => third.Inject(first));
        third.Inject(new EmptyCommand());
        first.Execute();
    }

    [Fact]
    public void BindRejectsMissingCompletion()
    {
        var proxy = new CommandInjectableCommand();
        IQueuedLifecycle repeat = new RepeaterCommand(new EmptyCommand(), Mock.Of<ICommandReceiver>(), proxy, 1);
        Assert.Throws<ArgumentNullException>(() => repeat.Bind(proxy, null!));
    }

    [Fact]
    public void CompletionFailurePreservesStepError()
    {
        var step = new InvalidOperationException("step");
        var cleanup = new IOException("completion");
        var proxy = new CommandInjectableCommand();
        var repeat = new RepeaterCommand(new ActionCommand(() => throw step), Mock.Of<ICommandReceiver>(), proxy, 1);
        proxy.Inject(repeat);
        ((IQueuedLifecycle)repeat).Bind(proxy, () => throw cleanup);
        var failure = Assert.Throws<AggregateException>(proxy.Execute);
        Assert.Equal([step, cleanup], failure.InnerExceptions);
        proxy.Execute();
    }

    [Fact]
    public void BrokenDeactivationPreservesQueueFailure()
    {
        var receive = new InvalidOperationException("receive");
        var cleanup = new IOException("deactivate");
        var proxy = new Mock<ICommandInjectable>();
        var entry = proxy.As<ICommand>().Object;
        proxy.Setup(x => x.Deactivate()).Throws(cleanup);
        var queue = new Mock<ICommandReceiver>();
        queue.Setup(x => x.Receive(entry)).Throws(receive);
        var role = Mock.Of<IStartable>(x => x.Injectable == proxy.Object && x.QueuedCommand == entry
            && x.Receiver == queue.Object && x.RepeatableCommand == new EmptyCommand());
        var failure = Assert.Throws<AggregateException>(new StartCommand(role).Execute);
        Assert.Equal([receive, cleanup], failure.InnerExceptions);
    }
}
