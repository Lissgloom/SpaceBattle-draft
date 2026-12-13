using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class RedirectingScopeTests
{
    [Fact]
    public async Task TwoGamesSwitchTogetherWithoutWaitingForInFlightResolution()
    {
        using var entered = new CountdownEvent(2);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var old = new Scope();
        Register(old, "Test.Switch.Shared", () =>
        {
            entered.Signal();
            release.Task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
            return 1;
        });
        var redirect = new RedirectingScope(old);
        var first = new Scope(redirect.Anchor);
        var second = new Scope(redirect.Anchor);
        Register(first, "Test.Switch.Local", () => 10);
        Register(second, "Test.Switch.Local", () => 20);

        var a = Start(first, 10);
        var b = Start(second, 20);
        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
            Assert.Same(old, redirect.Anchor.Parent);
            var prepared = new Scope(new Scope());
            Register(prepared, "Test.Switch.Shared", () => 2);
            redirect.Publish(prepared);
            Assert.Same(prepared, redirect.Anchor.Parent);
        }
        finally { release.TrySetResult(); }
        await Task.WhenAll(a, b).WaitAsync(TimeSpan.FromSeconds(10));

        static Task Start(Scope scope, int local) => Task.Factory.StartNew(() =>
            new InSeparateScopeCommand(new ActionCommand(() =>
            {
                Assert.Equal(1, IoC.Resolve<int>("Test.Switch.Shared"));
                Assert.Equal(2, IoC.Resolve<int>("Test.Switch.Shared"));
                Assert.Equal(local, IoC.Resolve<int>("Test.Switch.Local"));
            }), scope).Execute(), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    [Fact]
    public async Task MacroAssemblyKeepsOneVersionAcrossPublication()
    {
        using var specRead = new ManualResetEventSlim();
        using var released = new ManualResetEventSlim();
        var oldRoot = new Scope();
        var old = new Scope(oldRoot);
        var next = new Scope();
        var seen = new List<int>();
        Configure(old, 1, () =>
        {
            var spec = new[] { "Commands.Shared", "Commands.Shared" };
            specRead.Set();
            Assert.True(released.Wait(TimeSpan.FromSeconds(10)), "Publication did not release the old specification.");
            return spec;
        });
        Configure(next, 2, () => ["Commands.Shared"]);
        var redirect = new RedirectingScope(old);
        var local = new Scope(redirect.Anchor);
        var strategy = new CreateMacroCommandStrategy("Specs.Shared");
        var run = new InSeparateScopeCommand(new ActionCommand(() => strategy.Resolve(new object()).Execute()), local);
        var worker = Task.Run(run.Execute);
        try
        {
            Assert.True(specRead.Wait(TimeSpan.FromSeconds(5)), "The worker did not read the old specification.");
            redirect.Publish(next);
            Assert.Throws<InvalidOperationException>(() => Register(oldRoot, "blocked", () => 1));
            var batch = new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>> { ["blocked"] = _ => 1 });
            Assert.Throws<InvalidOperationException>(() => new InSeparateScopeCommand(batch, next).Execute());
            Assert.False(next.ContainsLocalKey("blocked"));
        }
        finally
        {
            released.Set();
            await worker.WaitAsync(TimeSpan.FromSeconds(10));
        }
        run.Execute();
        Assert.Equal([1, 1, 2], seen);

        void Configure(Scope scope, int version, Func<string[]> spec) => new InSeparateScopeCommand(new ActionCommand(() =>
        {
            new RegisterIoCDependencyMacroCommand().Execute();
            IoC.Resolve<ICommand>("IoC.Register", "Specs.Shared", _ => spec()).Execute();
            IoC.Resolve<ICommand>("IoC.Register", "Commands.Shared", _ => new ActionCommand(() => seen.Add(version))).Execute();
        }), scope).Execute();
    }

    [Fact]
    public async Task MacroExecutionKeepsTheAssemblyVersionAcrossLateResolutions()
    {
        using var firstRead = new ManualResetEventSlim();
        using var published = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(10);
        var v1 = new Scope();
        var v2 = new Scope();
        Register(v1, "Version", () => 1);
        Register(v2, "Version", () => 2);
        var redirect = new RedirectingScope(v1);
        var local = new Scope(redirect.Anchor);
        var seen = new List<int>();
        var fail = false;
        var failure = new InvalidOperationException();
        var strategy = new CreateMacroCommandStrategy("Spec");
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            new RegisterIoCDependencyMacroCommand().Execute();
            IoC.Resolve<ICommand>("IoC.Register", "Spec", _ => new[] { "ReadTwice" }).Execute();
            IoC.Resolve<ICommand>("IoC.Register", "ReadTwice", _ => new ActionCommand(() =>
            {
                seen.Add(IoC.Resolve<int>("Version"));
                firstRead.Set();
                Assert.True(published.Wait(timeout));
                seen.Add(IoC.Resolve<int>("Version"));
                if (fail) throw failure;
            })).Execute();
        }), local).Execute();

        var worker = Task.Run(() => InLocal(() => Assert.IsType<MacroCommand>(strategy.Resolve(new object())).Execute()));
        try
        {
            Assert.True(firstRead.Wait(timeout));
            redirect.Publish(v2);
        }
        finally
        {
            published.Set();
            await worker.WaitAsync(timeout);
        }
        fail = true;
        InLocal(() => Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => strategy.Resolve(new object()).Execute())));
        Assert.Equal([1, 1, 2, 2], seen);

        void InLocal(Action action) => new InSeparateScopeCommand(new ActionCommand(() =>
        {
            action();
            Assert.Same(local, IoC.Resolve<Scope>("Scopes.Current"));
        }), local).Execute();
    }

    [Fact]
    public async Task NestedMacroPreservesLocalLayersAndIsolatesScopeChangesAcrossPublication()
    {
        using var firstRead = new ManualResetEventSlim();
        using var published = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(10);
        var v1 = new Scope();
        var v2 = new Scope();
        Register(v1, "Version", () => 1);
        Register(v2, "Version", () => 2);
        var redirect = new RedirectingScope(v1);
        var game = new Scope(redirect.Anchor);
        var child = new Scope(game);
        Register(child, "Child", () => 20);
        var fail = false;
        var failure = new InvalidOperationException();
        ICommand ResolvePlan() => new CreateMacroCommandStrategy("Outer").Resolve(new object());
        void RegisterFactory(string key, Func<object[], object> factory) => IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            new RegisterIoCDependencyMacroCommand().Execute();
            RegisterFactory("Outer", _ => new[] { "Switch", "Nested" });
            RegisterFactory("Inner", _ => new[] { "Check" });
            RegisterFactory("Nested", new CreateMacroCommandStrategy("Inner").Resolve);
            RegisterFactory("Switch", _ => new ActionCommand(() =>
            {
                Assert.Equal(20, IoC.Resolve<int>("Child"));
                RegisterFactory("Execution", _ => 30);
                var local = IoC.Resolve<Scope>("Scopes.New");
                IoC.Resolve<ICommand>("Scopes.Current.Set", local).Execute();
                RegisterFactory("Private", _ => 40);
                Assert.Equal(40, IoC.Resolve<int>("Private"));
                if (fail) throw failure;
                IoC.Resolve<ICommand>("Scopes.Current.Set", new Scope()).Execute();
            }));
            RegisterFactory("Check", _ => new ActionCommand(() =>
            {
                Assert.Equal(20, IoC.Resolve<int>("Child"));
                Assert.Equal(30, IoC.Resolve<int>("Execution"));
                Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<int>("Private"));
                Assert.Equal(1, IoC.Resolve<int>("Version"));
                firstRead.Set();
                Assert.True(published.Wait(timeout));
                Assert.Equal(1, IoC.Resolve<int>("Version"));
            }));
        }), game).Execute();
        ICommand plan = null!;
        new InSeparateScopeCommand(new ActionCommand(() => plan = ResolvePlan()), game).Execute();
        var worker = Task.Run(() => new InSeparateScopeCommand(new ActionCommand(() =>
        {
            plan.Execute();
            Assert.Same(child, IoC.Resolve<Scope>("Scopes.Current"));
            Assert.Equal(2, IoC.Resolve<int>("Version"));
            Assert.False(child.ContainsLocalKey("Execution"));
            fail = true;
            Assert.Same(failure, Assert.Throws<InvalidOperationException>(plan.Execute));
            Assert.Same(child, IoC.Resolve<Scope>("Scopes.Current"));
        }), child).Execute());
        try
        {
            Assert.True(firstRead.Wait(timeout));
            redirect.Publish(v2);
        }
        finally
        {
            published.Set();
            await worker.WaitAsync(timeout);
        }
    }

    [Fact]
    public void PinnedMacroUsesItsOwnConfigurationOutsideTheOriginHierarchy()
    {
        var config = new Scope();
        Register(config, "Version", () => 1);
        var game = new Scope(new RedirectingScope(config).Anchor);
        ICommand plan = null!;
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            new RegisterIoCDependencyMacroCommand().Execute();
            IoC.Resolve<ICommand>("IoC.Register", "Spec", _ => new[] { "Check" }).Execute();
            IoC.Resolve<ICommand>("IoC.Register", "Check", _ => new ActionCommand(() => Assert.Equal(1, IoC.Resolve<int>("Version")))).Execute();
            plan = new CreateMacroCommandStrategy("Spec").Resolve(new object());
        }), game).Execute();
        var unrelated = new Scope(new Scope());
        Register(unrelated, "Version", () => 2);
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            plan.Execute();
            Assert.Equal(2, IoC.Resolve<int>("Version"));
        }), unrelated).Execute();
    }

    [Fact]
    public void RejectsNullAndMutableAncestryWithoutChangingActiveParent()
    {
        var original = new Scope();
        var redirect = new RedirectingScope(original);
        var other = new RedirectingScope(new Scope());
        Assert.Throws<ArgumentNullException>(() => new RedirectingScope(null!));
        Assert.Throws<ArgumentNullException>(() => redirect.Publish(null!));
        Assert.Throws<ArgumentException>(() => redirect.Publish(redirect.Anchor));
        Assert.Throws<ArgumentException>(() => redirect.Publish(new Scope(other.Anchor)));
        Assert.Throws<ArgumentException>(() => new RedirectingScope(new Scope(redirect.Anchor)));
        Assert.Same(original, redirect.Anchor.Parent);
    }

    private static void Register(Scope scope, string key, Func<int> strategy) =>
        new InSeparateScopeCommand(new ActionCommand(() =>
            IoC.Resolve<ICommand>("IoC.Register", key, _ => strategy()).Execute()), scope).Execute();
}