namespace SpaceBattle.Lib;

public sealed class TransactionalMacroCommand : ICommand, ITransactionalOperation
{
    private readonly ITransactionalOperation[] _operations;

    public TransactionalMacroCommand(IEnumerable<ITransactionalOperation> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        _operations = operations.ToArray();
        foreach (var operation in _operations)
            if (operation is null)
                throw new ArgumentException("Operation sequence must not contain null elements.", nameof(operations));
    }

    public void Apply(ITransactionContext transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        foreach (var operation in _operations) operation.Apply(transaction);
    }

    public void Execute()
    {
        var journal = new RollbackJournal();
        try { Apply(journal); }
        catch (Exception original)
        {
            var failures = journal.Rollback();
            if (failures.Count == 0) throw;
            failures.Insert(0, original);
            throw new AggregateException("The transaction and one or more compensations failed.", failures);
        }
        finally { journal.Close(); }
    }

    private sealed class RollbackJournal : ITransactionContext
    {
        private readonly Stack<Action> _compensations = new();
        private bool _closed;

        public void OnRollback(Action compensation)
        {
            ArgumentNullException.ThrowIfNull(compensation);
            if (_closed) throw new InvalidOperationException("The transaction is closed.");
            _compensations.Push(compensation);
        }

        public List<Exception> Rollback()
        {
            _closed = true;
            var failures = new List<Exception>();
            while (_compensations.TryPop(out var compensation))
            {
                try { compensation(); }
                catch (Exception error) { failures.Add(error); }
            }
            return failures;
        }

        public void Close()
        {
            _closed = true;
            _compensations.Clear();
        }
    }
}