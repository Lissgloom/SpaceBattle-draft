using SpaceBattle.Lib;
using Xunit;

namespace SpaceBattle.Tests;

public sealed class ProjectileInitializerTests
{
    [Fact]
    public void FirePublishesACompleteSnapshotAndDuplicateCannotReplaceIt()
    {
        var registry = new ProjectileRegistry();
        var id = Guid.NewGuid();
        var projectile = new ProjectileInitializer(registry, id);
        var state = new Shot(new Point(1, 2), new Vector(3, 4), new Angle(10), projectile);
        var fire = new FireCommand(state);
        fire.Execute();
        var published = registry.Get(id);
        Assert.Equal(new ProjectileInitialState(state.Position, state.Velocity, state.Direction), published);
        var changedCopy = published with { Position = new Point(8, 9) };
        Assert.NotEqual(changedCopy.Position, registry.Get(id).Position);
        Assert.Contains(id.ToString(), Assert.Throws<InvalidOperationException>(() => new FireCommand(state with { Position = changedCopy.Position }).Execute()).Message);
        Assert.Same(published, registry.Get(id));
    }

    [Fact]
    public void InvalidInitializationDoesNotPublishAnything()
    {
        var registry = new ProjectileRegistry();
        var id = Guid.NewGuid();
        var projectile = new ProjectileInitializer(registry, id);
        Assert.Throws<ArgumentNullException>(() => new ProjectileInitializer(null!, id));
        Assert.Throws<ArgumentException>(() => new ProjectileInitializer(registry, Guid.Empty));
        Assert.Throws<ArgumentNullException>(() => projectile.Initialize(null!, new Vector(1), new Angle(0)));
        Assert.Throws<ArgumentNullException>(() => projectile.Initialize(new Point(1), null!, new Angle(0)));
        Assert.Throws<ArgumentNullException>(() => projectile.Initialize(new Point(1), new Vector(1), null!));
        Assert.Throws<ArgumentException>(() => projectile.Initialize(new Point(1), new Vector(1, 2), new Angle(0)));
        Assert.Throws<KeyNotFoundException>(() => registry.Get(id));
    }

    private sealed record Shot(Point Position, Vector Velocity, Angle Direction, IWeaponized Projectile) : IShootable;
}