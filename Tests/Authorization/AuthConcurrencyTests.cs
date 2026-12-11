using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class AuthConcurrencyTests
{
    [Fact]
    public async Task LiveDecoratorDoesNotHoldRepositoryLockWhileInnerCommandRuns()
    {
        var acl = new AuthTreeRepository();
        acl.AddPermission("user", "object", "Move");
        var failure = new InvalidOperationException("Inner command failed.");
        using var entered = new ManualResetEventSlim();
        using var changed = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(5);
        var command = new AuthorizedCommandDecorator(new ActionCommand(() =>
        {
            entered.Set();
            Assert.True(changed.Wait(timeout));
            throw failure;
        }), new AuthTestContext(acl, "user", "object", "Move"));
        var execution = Task.Run(() => Assert.Throws<InvalidOperationException>(command.Execute));
        var revoke = Task.Run(() =>
        {
            Assert.True(entered.Wait(timeout));
            acl.RemovePermission("user", "object", "Move");
            changed.Set();
        });
        await Task.WhenAll(execution, revoke).WaitAsync(timeout + timeout);
        Assert.Same(failure, await execution);
        Assert.Throws<UnauthorizedAccessException>(command.Execute);
    }
    [Fact]
    public async Task RevocationDoesNotBlockRunningTickButDeniesNextSnapshot()
    {
        var acl = new AuthTreeRepository();
        Assert.Equal(0, acl.PolicyVersion);
        acl.AddPermission("user", "object", "Move");
        acl.AddPermission("user", "object", "Move");
        var snapshot = acl.CreateSnapshot();
        Assert.Equal(1, snapshot.PolicyVersion);
        using var resume = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var context = new SnapshotContext(snapshot);
        var tick = Task.Run(() => new AuthorizedCommandDecorator(new ActionCommand(() =>
        {
            entered.SetResult();
            Assert.True(resume.Wait(TimeSpan.FromSeconds(10)));
            new CheckPermissionCommand(context).Execute();
        }), context).Execute());
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Task.Run(() => acl.RemovePermission("user", "object", "Move")).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Throws<KeyNotFoundException>(() => acl.RemovePermission("user", "object", "Move"));
            Assert.Equal(2, acl.PolicyVersion);
            var next = acl.CreateSnapshot();
            Assert.Equal(2, next.PolicyVersion);
            Assert.Throws<UnauthorizedAccessException>(() => new CheckPermissionCommand(new SnapshotContext(next)).Execute());
            Assert.Equal(1, snapshot.PolicyVersion);
        }
        finally { resume.Set(); }
        await tick.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void ParallelUpdatesAndChecksPreserveIndependentGrants()
    {
        var acl = new AuthTreeRepository();
        Parallel.For(0, 128, i =>
        {
            var action = $"Action{i}";
            acl.AddPermission("user", "object", action);
            Assert.True(acl.CheckPermission("user", "object", action));
        });
        Parallel.For(0, 128, i =>
        {
            var action = $"Action{i}";
            Assert.True(acl.CheckPermission("user", "object", action));
            acl.RemovePermission("user", "object", action);
            Assert.False(acl.CheckPermission("user", "object", action));
        });
    }

    [Fact]
    public void SiblingGameScopesDoNotInheritEachOthersGrants()
    {
        var parent = new Scope();
        var first = new Scope(parent);
        var second = new Scope(parent);
        Parallel.Invoke(
            () => Run(first, "Move", "Rotate"),
            () => Run(second, "Rotate", "Move"));

        static void Run(Scope scope, string allowed, string denied)
        {
            new InSeparateScopeCommand(new ActionCommand(() =>
            {
                new RegisterAuthDependenciesCommand(new AuthTreeRepository()).Execute();
                var acl = IoC.Resolve<IAuthRepository>("Authorization.Repository");
                acl.AddPermission("user", "object", allowed);
                new CheckPermissionCommand(new AuthTestContext(acl, "user", "object", allowed)).Execute();
                Assert.Throws<UnauthorizedAccessException>(() =>
                    new CheckPermissionCommand(new AuthTestContext(acl, "user", "object", denied)).Execute());
            }), scope).Execute();
        }
    }

    [Fact]
    public void CheckUsesAuthenticatedPrincipalAndRejectsMissingPrincipal()
    {
        var acl = new AuthTreeRepository();
        acl.AddPermission("owner", "object", "Move");
        Assert.Throws<UnauthorizedAccessException>(() =>
            new CheckPermissionCommand(new AuthTestContext(acl, "guest", "object", "Move")).Execute());
        Assert.Throws<ArgumentNullException>(() => new CheckPermissionCommand(new MissingPrincipalContext(acl)).Execute());
    }

    private sealed record MissingPrincipalContext(IPermissionCheckRepository Repository) : IPermissionCheckContext
    {
        public IAuthenticatedPrincipal Principal => null!;
        public string ObjectId => "object";
        public string Action => "Move";
    }

    private sealed record SnapshotContext(IPermissionCheckRepository Repository) : IPermissionCheckContext, IAuthenticatedPrincipal
    {
        public IAuthenticatedPrincipal Principal => this;
        public string SubjectId => "user";
        public string ObjectId => "object";
        public string Action => "Move";
    }
}