using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class TransactionalMacroTests : IocFixture
{
    [Fact]
    public void NestedSuccessfulStepsAndPartiallyAppliedStepRollBackInReverseOrder()
    {
        var order = new List<int>();
        var original = new InvalidOperationException();
        var nested = new TransactionalMacroCommand([Step(2)]);
        var macro = new TransactionalMacroCommand([Step(1), nested, Step(3, original)]);
        Assert.Same(original, Assert.Throws<InvalidOperationException>(macro.Execute));
        Assert.Equal(new[] { 1, 2, 3, -3, -2, -1 }, order);

        StepOperation Step(int value, Exception? failure = null) => new(context =>
        {
            context.OnRollback(() => order.Add(-value));
            order.Add(value);
            if (failure is not null) throw failure;
        });
    }

    [Fact]
    public void CompensationFailureDoesNotPreventRemainingCompensations()
    {
        var original = new InvalidOperationException();
        var rollback = new NotSupportedException();
        bool restored = false;
        var macro = new TransactionalMacroCommand([new StepOperation(context =>
        {
            context.OnRollback(() => restored = true);
            context.OnRollback(() => throw rollback);
            throw original;
        })]);
        Assert.Equal(new Exception[] { original, rollback }, Assert.Throws<AggregateException>(macro.Execute).InnerExceptions);
        Assert.True(restored);
    }

    [Fact]
    public void SuccessfulExecutionDoesNotCompensateAndClosesTheJournal()
    {
        ITransactionContext? captured = null;
        int applied = 0;
        var source = new List<ITransactionalOperation> { new StepOperation(context =>
        {
            captured = context;
            Assert.Throws<ArgumentNullException>(() => context.OnRollback(null!));
            context.OnRollback(() => applied--);
            applied++;
        }) };
        var macro = new TransactionalMacroCommand(source);
        source.Clear();
        macro.Execute();
        Assert.Equal(1, applied);
        Assert.Throws<InvalidOperationException>(() => Assert.IsAssignableFrom<ITransactionContext>(captured).OnRollback(() => { }));
    }

    [Fact]
    public void SeparateFactoryValidatesShapeAndSupportsEmptyPlan()
    {
        new RegisterIoCDependencyTransactionalMacroCommand().Execute();
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>("Commands.TransactionalMacro"));
        IoC.Resolve<ICommand>("Commands.TransactionalMacro", (object)Array.Empty<ITransactionalOperation>()).Execute();
        Assert.Throws<ArgumentNullException>(() => new TransactionalMacroCommand(null!));
        Assert.Throws<ArgumentException>(() => new TransactionalMacroCommand([null!]));
        Assert.Throws<ArgumentNullException>(() => new TransactionalMacroCommand([]).Apply(null!));
    }

    [Fact]
    public void CoreArchitectureAndReadOnlyContract()
    {
        ArchitectureContractAssert.NoGlobalMutableState(typeof(IGameItem).Assembly);
        IReadOnlyGameItem item = new GameItem();
        Assert.Throws<KeyNotFoundException>(() => item.GetProperty("missing"));
        Assert.Null(typeof(IReadOnlyGameItem).GetMethod("SetProperty"));
    }

    private sealed class StepOperation(Action<ITransactionContext> apply) : ITransactionalOperation
    {
        public void Apply(ITransactionContext context) => apply(context);
    }
}