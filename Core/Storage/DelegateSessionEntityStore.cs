namespace SpaceBattle.Lib;

[System.ComponentModel.Description("Only calls through this instance share its lock. For direct or independent clients, implement ISessionEntityStore.SaveBatch with a storage-native transaction.")]
public sealed class DelegateSessionEntityStore : ISessionEntityStore
{
    private readonly object _gate = new();
    private readonly Action<string, IGameItem> _save;
    private readonly Action<string> _remove;
    private readonly Func<string, IGameItem> _retrieve;

    public DelegateSessionEntityStore(Action<string, IGameItem> save, Action<string> remove, Func<string, IGameItem> retrieve)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(remove);
        ArgumentNullException.ThrowIfNull(retrieve);
        _save = save;
        _remove = remove;
        _retrieve = retrieve;
    }

    private bool _isSaving;

    private void EnsureIdle()
    {
        if (_isSaving) throw new InvalidOperationException("A batch is being saved.");
    }

    public void Save(string entityId, IGameItem entity) { lock (_gate) { EnsureIdle(); _save(entityId, entity); } }
    public void Remove(string entityId) { lock (_gate) { EnsureIdle(); _remove(entityId); } }
    public IGameItem Retrieve(string entityId) { lock (_gate) { EnsureIdle(); return _retrieve(entityId); } }

    public void SaveBatch(IReadOnlyCollection<KeyValuePair<string, IGameItem>> entities)
    {
        lock (_gate)
        {
            EnsureIdle();
            var undo = new Stack<(string Id, IGameItem? Previous)>();
            _isSaving = true;
            try
            {
                var batch = SessionEntityBatch.Validate(entities);
                foreach (var (id, item) in batch)
                {
                    IGameItem? previous;
                    try { previous = _retrieve(id); }
                    catch (KeyNotFoundException) { previous = null; }
                    undo.Push((id, previous));
                    _save(id, item);
                }
            }
            catch (Exception primary)
            {
                var errors = new List<Exception> { primary };
                while (undo.TryPop(out var entry))
                {
                    try
                    {
                        if (entry.Previous is null) _remove(entry.Id);
                        else _save(entry.Id, entry.Previous);
                    }
                    catch (Exception rollback) { errors.Add(rollback); }
                }
                if (errors.Count > 1) throw new AggregateException(errors);
                throw;
            }
            finally { _isSaving = false; }
        }
    }
}