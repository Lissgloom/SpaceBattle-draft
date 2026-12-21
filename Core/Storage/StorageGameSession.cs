using System.Text.Json;

namespace SpaceBattle.Lib;

public sealed class StorageGameSession
{
    private readonly object _gate = new();
    private readonly Queue<PendingEntry> _pending = new();
    private readonly Dictionary<Guid, StorageCommandLink> _links = new();
    private readonly IStorageProfile _profile;
    private readonly string _profileId;
    private List<StorageCommandLink>? _decodingReferences;
    private bool _migrating;
    private bool _queueFrozen;
    private Ownership _ownership;
    private bool _restoring;
    private int _callbackDepth;

    private enum Ownership { Staged, Active, Retired, Aborted }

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
        session._ownership = Ownership.Active;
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
                if (schema.Count != properties.Count) throw new InvalidDataException("Snapshot does not match the property schema.");
                foreach (var (name, codecId) in schema)
                {
                    if (!properties.TryGetValue(name, out var property) || property.Codec != codecId)
                        throw new InvalidDataException("Snapshot uses an incompatible property or value codec.");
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
            CheckOwner();
            var entry = Prepare(descriptor);
            try { InvokeCallback(() => { Decode(entry); return true; }); }
            catch { _links.Remove(entry.Descriptor.Id); throw; }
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
        if (descriptor.Id == Guid.Empty) throw new ArgumentException("The FIFO ID cannot be empty.", nameof(descriptor));
        if (descriptor.Payload.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            throw new ArgumentException("The FIFO payload is required.", nameof(descriptor));
        var copy = descriptor with { Payload = descriptor.Payload.Clone() };
        var link = new StorageCommandLink(copy.Id, ExecuteLinked);
        _links.Add(copy.Id, link);
        return new PendingEntry(copy, link);
    }

    private void Stage(StorageCommandDescriptor descriptor) => _pending.Enqueue(Prepare(descriptor));

    private void ExecuteLinked(ICommand command)
    {
        lock (_gate)
        {
            CheckOwner();
            if (_migrating) throw new InvalidOperationException("Cannot execute a link during transfer.");
            InvokeCallback(() => { command.Execute(); return true; });
        }
    }

    private object ResolveLinkArgument(object[] args)
    {
        if (args.Length != 1) throw new ArgumentException("Expected one FIFO ID.", nameof(args));
        ArgumentNullException.ThrowIfNull(args[0]);
        if (args[0] is not Guid id) throw new ArgumentException("Expected a GUID FIFO ID.", nameof(args));
        return ResolveLink(id);
    }

    private StorageCommandLink ResolveLink(Guid id)
    {
        lock (_gate)
        {
            if (!_links.TryGetValue(id, out var link))
            {
                if (_restoring) throw new FormatException($"Command link {id} does not refer to an entry in the snapshot FIFO.");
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
                .Decode(descriptor.Payload, Repository);
        }
        finally { _decodingReferences = previous; }
    }

    public void DetachCommandLink(string entityId, string propertyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        lock (_gate)
        {
            CheckOwner();
            if (_migrating) throw new InvalidOperationException("Cannot detach a link during transfer.");
            var item = Repository.Retrieve(entityId);
            InvokeCallback(() =>
            {
                var codec = _profile.GetProperties(entityId)[propertyName];
                if (ValueCodec(codec) is not StorageCommandLinkCodec)
                    throw new InvalidOperationException("Only properties using StorageCommandLinkCodec support detachment.");
                item.SetProperty(propertyName, new StorageDetachedCommandReference());
                return true;
            });
        }
    }

    public bool TryExecuteNext()
    {
        lock (_gate)
        {
            CheckQueueWritable();
            if (_migrating || _ownership == Ownership.Retired) return false;
            CheckOwner();
            if (!_pending.TryDequeue(out var entry)) return false;
            _links.Remove(entry.Descriptor.Id);
            entry.Command.Execute();
            return true;
        }
    }

    public byte[] Save()
    {
        lock (_gate)
        {
            CheckOwner();
            CheckSnapshotBoundary();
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
            CheckOwner();
            CheckSnapshotBoundary();
            if (_migrating) throw new InvalidOperationException("Transfer is already in progress.");
            snapshot = Capture(out prefix);
            _migrating = true;
        }

        StorageGameSession? destination = null;
        var accepting = true;
        StorageGameSession PrepareDestination(Scope parent)
        {
            lock (_gate)
            {
                if (!accepting || destination is not null)
                    throw new InvalidOperationException("Only one destination may be prepared during transfer.");
                return destination = RestoreStaged(snapshot, parent);
            }
        }

        try
        {
            restoreAtDestination(PrepareDestination);
            lock (_gate)
            {
                accepting = false;
                if (destination is null) throw new InvalidOperationException("Transfer callback did not prepare a destination.");
                lock (destination._gate)
                {
                    _queueFrozen = true;
                    try { destination.AppendTail(_pending.Skip(prefix)); }
                    finally { _queueFrozen = false; }
                    _pending.Clear();
                    _links.Clear();
                    _ownership = Ownership.Retired;
                    destination._ownership = Ownership.Active;
                }
                return destination;
            }
        }
        finally
        {
            lock (_gate)
            {
                accepting = false;
                _migrating = false;
                if (_ownership != Ownership.Retired && destination is not null) destination.Abort();
            }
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
            _ownership = Ownership.Aborted;
            _pending.Clear();
            _links.Clear();
        }
    }

    private byte[] Capture(out int prefix)
    {
        var pending = _pending.ToArray();
        prefix = pending.Length;
        _queueFrozen = true;
        try { return InvokeCallback(() => Serialize(pending)); }
        finally { _queueFrozen = false; }
    }

    private byte[] Serialize(PendingEntry[] pending)
    {
        var savedLinks = pending.ToDictionary(entry => entry.Descriptor.Id, entry => entry.Command);
        foreach (var entry in pending)
            foreach (var link in entry.References) ValidateLink(link, savedLinks);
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
        if (value is StorageCommandLink link) ValidateLink(link, savedLinks);
        return ValueCodec(codec).Encode(InMemoryGameRepository.ValueForEncoding(value), items);
    }

    private static void ValidateLink(StorageCommandLink link, IReadOnlyDictionary<Guid, StorageCommandLink> savedLinks)
    {
        if (!ReferenceEquals(savedLinks.GetValueOrDefault(link.Id), link))
            throw new InvalidOperationException($"Command link {link.Id} does not refer to an entry in the saved FIFO.");
    }

    private sealed record PendingEntry(StorageCommandDescriptor Descriptor, StorageCommandLink Command)
    {
        public List<StorageCommandLink> References { get; } = new();
    }

    private static IStorageValueCodec ValueCodec(string id) => IoC.Resolve<IStorageValueCodec>("Storage.Values." + id);

    private void CheckSnapshotBoundary()
    {
        if (_callbackDepth != 0)
            throw new InvalidOperationException("Cannot save or transfer a session from a running command, codec or profile callback.");
    }

    private T InvokeCallback<T>(Func<T> callback)
    {
        _callbackDepth++;
        try { return InScope(Scope, callback); }
        finally { _callbackDepth--; }
    }

    private void CheckQueueWritable()
    {
        if (_queueFrozen) throw new InvalidOperationException("The queue is frozen during capture or tail handoff.");
    }

    private void CheckOwner()
    {
        CheckQueueWritable();
        if (_ownership != Ownership.Active) throw new InvalidOperationException($"The session cannot act as owner: {_ownership}.");
    }

    private static T InScope<T>(Scope scope, Func<T> action)
    {
        T result = default!;
        new InSeparateScopeCommand(new ActionCommand(() => result = action()), scope).Execute();
        return result;
    }
}