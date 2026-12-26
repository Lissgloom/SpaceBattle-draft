namespace SpaceBattle.Lib;

internal sealed record FuelMotion(IMoving Role, object Argument)
{
    public static FuelMotion Bind(object target)
    {
        (Predicate<object> Supports, Func<object, FuelMotion> Bind)[] models =
        [
            (HasSpeed, Scalar),
            (_ => true, source => new FuelMotion(IoC.Resolve<IMoving>("Adapters.IMoving", source), source))
        ];
        return models.First(model => model.Supports(target)).Bind(target);
    }

    private static FuelMotion Scalar(object target)
    {
        var item = (IGameItem)target;
        var role = new ScalarFuelMotion(item, () => IoC.Resolve<Vector>("Fuel.Velocity.FromScalar", item));
        return new FuelMotion(role, role);
    }

    private static bool HasSpeed(object target)
    {
        try { return target is IGameItem item && item.GetProperty("Speed") is not null; }
        catch (KeyNotFoundException) { return false; }
    }
}
