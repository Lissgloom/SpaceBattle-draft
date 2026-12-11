namespace SpaceBattle.Lib;

public sealed class RedirectingScope
{
    public RedirectingScope(Scope initialParent)
    {
        FreezeConfiguration(initialParent);
        Anchor = new Scope(initialParent, redirecting: true);
    }

    public Scope Anchor { get; }

    public void Publish(Scope preparedParent)
    {
        FreezeConfiguration(preparedParent);
        Anchor.PublishParent(preparedParent);
    }

    private static void FreezeConfiguration(Scope parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        for (Scope? scope = parent; scope is not null; scope = scope.Parent)
            if (scope.IsRedirecting)
                throw new ArgumentException("Published configuration must have fixed ancestry.", nameof(parent));
        for (Scope? scope = parent; scope is not null; scope = scope.Parent) scope.Freeze();
    }
}