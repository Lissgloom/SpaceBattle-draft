using Moq;
using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public class MacroCompositionTests : IocFixture
{
    [Fact]
    public void PinnedPlanPublishesTogetherAndCompensatesRejectedVersion()
    {
        var original = IoC.Resolve<Scope>("Scopes.Current");
        var store = new GameItem(new Dictionary<string, object> { ["a"] = 0, ["b"] = 0 });
        var sink = new Mock<IAtomicGameItem>(MockBehavior.Strict);
        sink.Setup(x => x.GetProperty(It.IsAny<string>())).Returns((string key) => store.GetProperty(key));
        sink.Setup(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()))
            .Callback((IReadOnlyDictionary<string, object> batch) =>
            {
                Assert.Equal(2, batch.Count);
                Assert.Equal(batch["a"], batch["b"]);
                if ((int)batch["a"] == 2) throw new InvalidOperationException("Rejected version");
                store.Publish(batch);
            });
        var item = new TransactionalGameItem(sink.Object);
        var undo = new List<string>();
        var strategy = new CreateMacroCommandStrategy("Specs.Plan");

        Scope Configuration(int version)
        {
            var scope = new Scope();
            new InSeparateScopeCommand(new ActionCommand(() =>
            {
                new RegisterIoCDependencyMacroCommand().Execute();
                Register("Version", _ => version);
                Register("Specs.Cycle", _ => new[] { "Cycle" });
                Register("Cycle", new CreateMacroCommandStrategy("Specs.Cycle").Resolve);
                Register("Specs.Plan", _ => new[] { "Update" });
                Register("Update", args => new TransactionalMacroCommand(
                    new[] { "a", "b" }.Select(key => new Operation(tx =>
                    {
                        var target = (TransactionalGameItem)args[0];
                        target.SetProperty(key, IoC.Resolve<int>("Version"));
                        tx.OnRollback(() => undo.Add(key));
                        object? observed = null;
                        var reader = new Thread(() => observed = target.GetProperty(key));
                        reader.Start();
                        Assert.True(reader.Join(TimeSpan.FromSeconds(5)));
                        Assert.Equal(version - 1, observed);
                    }))));
            }), scope).Execute();
            return scope;
        }

        var redirect = new RedirectingScope(Configuration(1));
        var next = Configuration(2);
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Contains("Specs.Cycle -> Specs.Cycle",
                Assert.Throws<InvalidOperationException>(() => IoC.Resolve<ICommand>("Cycle", item)).Message);
            var first = strategy.Resolve(item);
            redirect.Publish(next);
            item.ExecuteInTransaction(first);
            Assert.Empty(undo);
            var error = Assert.Throws<InvalidOperationException>(() => item.ExecuteInTransaction(strategy.Resolve(item)));
            Assert.Equal("Rejected version", error.Message);
            Assert.Equal(new[] { "b", "a" }, undo);
            Assert.Same(redirect.Anchor, IoC.Resolve<Scope>("Scopes.Current"));
        }), redirect.Anchor).Execute();
        Assert.Same(original, IoC.Resolve<Scope>("Scopes.Current"));
        Assert.Equal(1, store.GetProperty("a"));
        Assert.Equal(1, store.GetProperty("b"));
        sink.Verify(x => x.Publish(It.IsAny<IReadOnlyDictionary<string, object>>()), Times.Exactly(2));
    }

    private sealed class Operation(Action<ITransactionContext> apply) : ITransactionalOperation
    {
        public void Apply(ITransactionContext transaction) => apply(transaction);
    }

    private static void Register(string key, Func<object[], object> factory) =>
        IoC.Resolve<ICommand>("IoC.Register", key, factory).Execute();
}
