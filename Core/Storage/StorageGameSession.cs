using System.Text.Json;

namespace SpaceBattle.Lib;

public sealed class StorageGameSession
{
    private readonly object _gate = new();
    private readonly Queue<PendingEntry> _pending = new();
    private readonly Dictionary<Guid, StorageCommandLink> _links = new();
    private readonly HashSet<Guid> _activeLinks = [];
    private readonly IStorageProfile _profile;
    private readonly string _profileId;
    private List<IStorageQueueReference>? _decodingReferences;
    private StorageSessionState _state = new StorageSessionState.Blocked("The session cannot act as owner: Staged.");
    private bool _restoring;
    private int _callbackDepth;

    private StorageGameSession(Scope scope, string profileId, IStorageProfile profile, long generation, InMemoryGameRepository repository)
    {
        Scope = scope;
        _profileId = profileId;
        _profile = profile;
        Generation = generation;
        Repository = repository;
    }

    public Scope Scope { get; }
    public long Generation { get; }
    public IGameEntityReader Entities => Repository;
    private InMemoryGameRepository Repository { get; }

    public static StorageGameSession Restore(byte[] snapshot, Scope parent)
    {
        var session = RestoreStaged(snapshot, parent);
        session._state = new StorageSessionState.Active();
        return session;
    }

    private static StorageGameSession RestoreStaged(byte[] snapshot, Scope parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        var model = StorageSnapshot.Read(snapshot);
        var scope = new Scope(parent);
        return InScope(scope, () =>
        {
            var repository = new InMemoryGameRepository();
            var profile = IoC.Resolve<IStorageProfile>("Storage.Profiles." + model.Profile);
            profile.Configure();
            var session = new StorageGameSession(scope, model.Profile, profile, model.Generation, repository) { _restoring = true };
            new DependencyRegistrationCommand(new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
            {
                ["Storage.CommandLink"] = session.ResolveLinkArgument
            }).Execute();
            foreach (var descriptor in model.Pending) session.Stage(descriptor);
            foreach (var entity in model.Entities) repository.Save(entity.Id, new GameItem());
            foreach (var entity in model.Entities)
            {
                var schema = profile.GetProperties(entity.Id);
                var properties = entity.Properties.ToDictionary(property => property.Name, StringComparer.Ordinal);
                StorageGuard.RejectSchema(schema.Count != properties.Count,
                    "Snapshot does not match the property schema.");
                foreach (var (name, codecId) in schema)
                {
                    StorageGuard.RejectSchema(!properties.TryGetValue(name, out var property) || property.Codec != codecId,
                        "Snapshot uses an incompatible property or value codec.");
                    repository.Retrieve(entity.Id).SetProperty(name, ValueCodec(codecId).Decode(property.Payload, repository));
                }
            }
            foreach (var entry in session._pending) session.Decode(entry);
            session._restoring = false;
            foreach (var entity in model.Entities) profile.RestoreRuntimeProperties(entity.Id, repository.Retrieve(entity.Id));
            return session;
        });
    }

    public void Enqueue(StorageCommandDescriptor descriptor)
    {
        lock (_gate)
        {
            _state.RequireOwner();
            var entry = Prepare(descriptor);
            var previous = _state;
            _state = new StorageSessionState.Blocked("The queue is frozen during command decoding.");
            try { InvokeCallback(() => { Decode(entry); return true; }); }
            catch { _links.Remove(entry.Descriptor.Id); throw; }
            finally { _state = previous; }
            _pending.Enqueue(entry);
        }
    }

    public int PendingCount
    {
        get { lock (_gate) return _pending.Count; }
    }

    private PendingEntry Prepare(StorageCommandDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentException.ThrowIfNullOrWhiteSpace(descriptor.Codec);
        StorageGuard.RejectArgument(descriptor.Id == Guid.Empty, "The FIFO ID cannot be empty.", nameof(descriptor));
        StorageGuard.RejectArgument(descriptor.Payload.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null,
            "The FIFO payload is required.", nameof(descriptor));
        var copy = descriptor with { Payload = StorageSnapshot.CopyPayload(descriptor.Payload) };
        var link = new StorageCommandLink(copy.Id, ExecuteLinked);
        _links.Add(copy.Id, link);
        return new PendingEntry(copy, link);
    }

    private void Stage(StorageCommandDescriptor descriptor) => _pending.Enqueue(Prepare(descriptor));

    private void ExecuteLinked(Guid commandId, ICommand command)
    {
        lock (_gate)
        {
            _state.RequireExclusive("Cannot execute a link during transfer.");
            StorageGuard.RejectState(!_activeLinks.Add(commandId), "Cyclic command link execution detected");
            try { InvokeCallback(() => { command.Execute(); return true; }); }
            finally { _activeLinks.Remove(commandId); }
        }
    }

    private object ResolveLinkArgument(object[] args)
    {
        StorageGuard.RejectArgument(args.Length != 1, "Expected one FIFO ID.", nameof(args));
        ArgumentNullException.ThrowIfNull(args[0]);
        StorageGuard.RejectArgument(args[0] is not Guid, "Expected a GUID FIFO ID.", nameof(args));
        return ResolveLink((Guid)args[0]);
    }

    private StorageCommandLink ResolveLink(Guid id)
    {
        lock (_gate)
        {
            if (!_links.TryGetValue(id, out var link))
            {
                StorageGuard.RejectFormat(_restoring,
                    $"Command link {id} does not refer to an entry in the snapshot FIFO.");
                throw new KeyNotFoundException($"Unknown command link {id}.");
            }
            _decodingReferences?.Add(link);
            return link;
        }
    }

    private void Decode(PendingEntry entry)
    {
        var previous = _decodingReferences;
        _decodingReferences = entry.References;
        try
        {
            var descriptor = entry.Descriptor;
            entry.Command.Target = IoC.Resolve<IStorageCommandCodec>("Storage.Commands." + descriptor.Codec)
                .Decode(descriptor.Payload, Repository)
                ?? throw new InvalidDataException("The storage codec returned no command.");
        }
        finally { _decodingReferences = previous; }
    }

    public void DetachCommandLink(string entityId, string propertyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        lock (_gate)
        {
            _state.RequireExclusive("Cannot detach a link during transfer.");
            var item = Repository.Retrieve(entityId);
            InvokeCallback(() =>
            {
                var codec = _profile.GetProperties(entityId)[propertyName];
                var links = ValueCodec(codec) as IStorageLinkCodec
                    ?? throw new InvalidOperationException("Only properties using StorageCommandLinkCodec support detachment.");
                links.Detach(item, propertyName);
                return true;
            });
        }
    }

    public bool TryExecuteNext()
    {
        lock (_gate)
        {
            if (!_state.CanExecute() || !_pending.TryPeek(out var head)) return false;
            StorageGuard.RejectState(_activeLinks.Contains(head.Descriptor.Id), "Cyclic command link execution detected");
            _pending.Dequeue();
            _links.Remove(head.Descriptor.Id);
            head.Command.Execute();
            return true;
        }
    }

    public byte[] Save()
    {
        lock (_gate)
        {
            CheckSnapshotBoundary();
            _state.RequireOwner();
            return Capture(out _);
        }
    }

    public StorageGameSession Transfer(Action<Func<Scope, StorageGameSession>> restoreAtDestination)
    {
        ArgumentNullException.ThrowIfNull(restoreAtDestination);
        byte[] snapshot;
        int prefix;
        lock (_gate)
        {
            CheckSnapshotBoundary();
            _state.RequireOwner();
            _state.RequireExclusive("Transfer is already in progress.");
            snapshot = Capture(out prefix);
            _state = new StorageSessionState.Migrating();
        }

        StorageGameSession? destination = null;
        var accepting = true;
        StorageGameSession PrepareDestination(Scope parent)
        {
            lock (_gate)
            {
                StorageGuard.RejectState(!accepting || destination is not null,
                    "Only one destination may be prepared during transfer.");
                accepting = false;
                try { return destination = RestoreStaged(snapshot, parent); }
                finally { accepting = true; }
            }
        }

        try
        {
            restoreAtDestination(PrepareDestination);
            lock (_gate)
            {
                accepting = false;
                StorageGuard.RejectState(destination is null, "Transfer callback did not prepare a destination.");
                lock (destination._gate)
                {
                    var previous = _state;
                    _state = StorageSessionState.Frozen();
                    try { destination.AppendTail(_pending.Skip(prefix)); }
                    finally { _state = previous; }
                    _pending.Clear();
                    _links.Clear();
                    _state = new StorageSessionState.Retired();
                    destination._state = new StorageSessionState.Active();
                }
                return destination;
            }
        }
        catch
        {
            lock (_gate)
            {
                accepting = false;
                _state = new StorageSessionState.Active();
                destination?.Abort();
            }
            throw;
        }
    }

    private void AppendTail(IEnumerable<PendingEntry> tail)
    {
        var batch = tail.Select(entry => Prepare(entry.Descriptor)).ToArray();
        InScope(Scope, () =>
        {
            foreach (var entry in batch) Decode(entry);
            return true;
        });
        _pending.EnsureCapacity(checked(_pending.Count + batch.Length));
        foreach (var entry in batch) _pending.Enqueue(entry);
    }

    private void Abort()
    {
        lock (_gate)
        {
            _state = new StorageSessionState.Blocked("The session cannot act as owner: Aborted.");
            _pending.Clear();
            _links.Clear();
        }
    }

    private byte[] Capture(out int prefix)
    {
        var pending = _pending.ToArray();
        prefix = pending.Length;
        var previous = _state;
        _state = StorageSessionState.Frozen();
        try { return InvokeCallback(() => Serialize(pending)); }
        finally { _state = previous; }
    }

    private byte[] Serialize(PendingEntry[] pending)
    {
        var savedLinks = pending.ToDictionary(entry => entry.Descriptor.Id, entry => entry.Command);
        foreach (var entry in pending)
            foreach (var link in entry.References) link.RequireMembership(savedLinks);
        var items = Repository.CaptureIndex();
        var entities = items.Select(pair => new StorageEntitySnapshot(pair.Key,
            _profile.GetProperties(pair.Key).Select(property => new StorageEncodedProperty(property.Key, property.Value,
                EncodeProperty(pair.Value.GetProperty(property.Key), property.Value, items, savedLinks))).ToArray())).ToArray();
        return JsonSerializer.SerializeToUtf8Bytes(new StorageSnapshot(_profileId, Generation, entities,
            pending.Select(entry => entry.Descriptor).ToArray()));
    }

    private static JsonElement EncodeProperty(object value, string codec, IReadOnlyDictionary<string, IGameItem> items,
        IReadOnlyDictionary<Guid, StorageCommandLink> savedLinks)
    {
        (value as IStorageQueueReference)?.RequireMembership(savedLinks);
        var payload = ValueCodec(codec).Encode(InMemoryGameRepository.ValueForEncoding(value), items);
        return StorageSnapshot.CopyPayload(payload);
    }

    private sealed record PendingEntry(StorageCommandDescriptor Descriptor, StorageCommandLink Command)
    {
        public List<IStorageQueueReference> References { get; } = new();
    }

    private static IStorageValueCodec ValueCodec(string id) => IoC.Resolve<IStorageValueCodec>("Storage.Values." + id);

    private void CheckSnapshotBoundary()
    {
        StorageGuard.RejectState(_callbackDepth != 0,
            "Cannot save or transfer a session from a running command, codec or profile callback.");
    }

    private T InvokeCallback<T>(Func<T> callback)
    {
        _callbackDepth++;
        try { return InScope(Scope, callback); }
        finally { _callbackDepth--; }
    }

    private static T InScope<T>(Scope scope, Func<T> action)
    {
        T result = default!;
        new InSeparateScopeCommand(new ActionCommand(() => result = action()), scope).Execute();
        return result;
    }
}
