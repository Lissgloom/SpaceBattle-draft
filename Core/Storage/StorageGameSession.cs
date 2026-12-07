using System.Text.Json;

namespace SpaceBattle.Lib;

// Owns execution and the FIFO. The host must not mutate items outside a session command.
public sealed class StorageGameSession
{
    private readonly object _gate = new();
    private readonly Queue<PendingEntry> _pending = new();
    private readonly Dictionary<Guid, StorageCommandLink> _links = new();
    private readonly IStorageProfile _profile;
    private readonly string _profileId;
    private List<StorageCommandLink>? _decodingReferences;
    private bool _migrating;
    private bool _retired;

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
        ArgumentNullException.ThrowIfNull(parent);
        var model = JsonSerializer.Deserialize<StorageSnapshot>(snapshot)
            ?? throw new InvalidDataException("Missing storage snapshot.");
        ArgumentException.ThrowIfNullOrWhiteSpace(model.Profile);
        ArgumentOutOfRangeException.ThrowIfNegative(model.Generation);
        var scope = new Scope(parent);
        return InScope(scope, () =>
        {
            var repository = new InMemoryGameRepository();
            var profile = IoC.Resolve<IStorageProfile>("Storage.Profiles." + model.Profile);
            profile.Configure();
            var session = new StorageGameSession(scope, model.Profile, profile, model.Generation, repository);
            IoC.Resolve<ICommand>("IoC.Register", "Storage.CommandLink", args => session.ResolveLink((Guid)args[0])).Execute();
            foreach (var descriptor in model.Pending) session.Stage(descriptor);
            foreach (var entity in model.Entities) repository.Save(entity.Id, new GameItem());
            foreach (var entity in model.Entities)
            {
                var schema = profile.GetProperties(entity.Id);
                var properties = entity.Properties.ToDictionary(property => property.Name, StringComparer.Ordinal);
                if (schema.Count != properties.Count) throw new InvalidDataException("Snapshot does not match the property schema.");
                foreach (var (name, codecId) in schema)
                {
                    var property = properties[name];
                    if (property.Codec != codecId) throw new InvalidDataException("Snapshot uses an incompatible value codec.");
                    repository.Retrieve(entity.Id).SetProperty(name, ValueCodec(codecId).Decode(property.Payload, repository));
                }
            }
            foreach (var entity in model.Entities) profile.RestoreRuntimeProperties(entity.Id, repository.Retrieve(entity.Id));
            foreach (var entry in session._pending) session.Decode(entry);
            return session;
        });
    }

    public void Enqueue(StorageCommandDescriptor descriptor)
    {
        lock (_gate)
        {
            CheckOwner();
            var entry = Prepare(descriptor);
            try { InScope(Scope, () => { Decode(entry); return true; }); }
            catch { _links.Remove(entry.Descriptor.Id); throw; }
            _pending.Enqueue(entry);
        }
    }

    private PendingEntry Prepare(StorageCommandDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentException.ThrowIfNullOrWhiteSpace(descriptor.Codec);
        var copy = descriptor with { Payload = descriptor.Payload.Clone() };
        var link = new StorageCommandLink(copy.Id);
        _links.Add(copy.Id, link);
        return new PendingEntry(copy, link);
    }

    private void Stage(StorageCommandDescriptor descriptor) => _pending.Enqueue(Prepare(descriptor));

    private StorageCommandLink ResolveLink(Guid id)
    {
        lock (_gate)
        {
            var link = _links[id];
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
            var codec = _profile.GetProperties(entityId)[propertyName];
            InScope(Scope, () =>
            {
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
            if (_migrating || _retired || !_pending.TryDequeue(out var entry)) return false;
            _links.Remove(entry.Descriptor.Id);
            new InSeparateScopeCommand(entry.Command, Scope).Execute();
            return true;
        }
    }

    public byte[] Save()
    {
        lock (_gate)
        {
            CheckOwner();
            return Capture();
        }
    }

    public StorageGameSession Transfer(Func<byte[], StorageGameSession> restoreAtDestination)
    {
        ArgumentNullException.ThrowIfNull(restoreAtDestination);
        byte[] snapshot;
        int prefix;
        lock (_gate)
        {
            CheckOwner();
            if (_migrating) throw new InvalidOperationException("Transfer is already in progress.");
            snapshot = Capture();
            prefix = _pending.Count;
            _migrating = true;
        }

        try
        {
            // This callback may dispatch restoration to another worker. The staged result must not be published yet.
            var destination = restoreAtDestination(snapshot);
            if (ReferenceEquals(destination, this)) throw new InvalidOperationException("Transfer needs a fresh session.");
            lock (_gate)
            {
                foreach (var entry in _pending.Skip(prefix)) destination.Enqueue(entry.Descriptor);
                _retired = true;
                _pending.Clear();
                _links.Clear();
                return destination;
            }
        }
        finally { lock (_gate) _migrating = false; }
    }

    private byte[] Capture() => InScope(Scope, () =>
    {
        var pending = _pending.ToArray();
        var savedLinks = pending.ToDictionary(entry => entry.Descriptor.Id, entry => entry.Command);
        foreach (var entry in pending)
            foreach (var link in entry.References) ValidateLink(link, savedLinks);
        var items = Repository.CaptureIndex();
        var entities = items.Select(pair => new StorageEntitySnapshot(pair.Key,
            _profile.GetProperties(pair.Key).Select(property => new StorageEncodedProperty(property.Key, property.Value,
                EncodeProperty(pair.Value.GetProperty(property.Key), property.Value, items, savedLinks))).ToArray())).ToArray();
        return JsonSerializer.SerializeToUtf8Bytes(new StorageSnapshot(_profileId, Generation, entities,
            pending.Select(entry => entry.Descriptor).ToArray()));
    });

    private static JsonElement EncodeProperty(object value, string codec, IReadOnlyDictionary<string, IGameItem> items,
        IReadOnlyDictionary<Guid, StorageCommandLink> savedLinks)
    {
        if (value is StorageCommandLink link) ValidateLink(link, savedLinks);
        return ValueCodec(codec).Encode(value, items);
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

    private void CheckOwner()
    {
        if (_retired) throw new InvalidOperationException("The source session has been retired.");
    }

    private static T InScope<T>(Scope scope, Func<T> action)
    {
        T result = default!;
        new InSeparateScopeCommand(new ActionCommand(() => result = action()), scope).Execute();
        return result;
    }
}