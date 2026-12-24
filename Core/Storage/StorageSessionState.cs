namespace SpaceBattle.Lib;

internal abstract class StorageSessionState
{
    public abstract void RequireOwner();

    public virtual void RequireExclusive(string reason) => RequireOwner();

    public virtual bool CanExecute()
    {
        RequireOwner();
        return true;
    }

    internal class Active : StorageSessionState
    {
        public override void RequireOwner() { }
    }

    internal sealed class Migrating : Active
    {
        public override void RequireExclusive(string reason) => throw new InvalidOperationException(reason);
        public override bool CanExecute() => false;
    }

    internal class Blocked(string message) : StorageSessionState
    {
        public override void RequireOwner() => throw new InvalidOperationException(message);
    }

    internal sealed class Retired() : Blocked("The session cannot act as owner: Retired.")
    {
        public override bool CanExecute() => false;
    }

    public static StorageSessionState Frozen() => new Blocked("The queue is frozen during capture or tail handoff.");
}
