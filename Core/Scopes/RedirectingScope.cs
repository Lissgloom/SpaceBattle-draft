namespace SpaceBattle.Lib;

// A group of game scopes shares Anchor; only the host retains this publication handle.
public sealed class RedirectingScope
{
    public RedirectingScope(Scope initialParent)
    {
        Validate(initialParent);
        Anchor = new Scope(initialParent, redirecting: true);
    }

    public Scope Anchor { get; }

    public void Publish(Scope preparedParent)
    {
        Validate(preparedParent);
        Anchor.PublishParent(preparedParent);
    }

    // A published configuration has a fixed ancestry. This also rules out cycles even
    // when two independent groups attempt to publish at the same time.
    private static void Validate(Scope parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        for (Scope? scope = parent; scope is not null; scope = scope.Parent)
            if (scope.IsRedirecting)
                throw new ArgumentException("Published configuration must have fixed ancestry.", nameof(parent));
    }
}