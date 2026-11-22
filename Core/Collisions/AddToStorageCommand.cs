namespace SpaceBattle.Lib;

public class AddToStorageCommand : ICommand
{
    private readonly ICollisionStorageEntry _entry;

    public AddToStorageCommand(ICollisionStorageEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entry = entry;
    }

    public void Execute()
    {
        var form1 = _entry.FirstForm;
        var form2 = _entry.SecondForm;
        var tree = _entry.Tree;
        var storage = _entry.Storage;

        ArgumentException.ThrowIfNullOrWhiteSpace(form1);
        ArgumentException.ThrowIfNullOrWhiteSpace(form2);
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(storage);

        storage[(form1, form2)] = tree;
        storage[(form2, form1)] = tree;
    }
}
