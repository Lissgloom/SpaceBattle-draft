namespace SpaceBattle.Lib;

public class RegisterLoopCanProceedStandardCommand : SpaceBattle.Lib.ICommand
{
    public void Execute()
    {
        LoopStrategyRegistration.Publish(
            "Engine.Loop.CanProceed",
            () =>
            {
                var container = IoC.Resolve<ICommandContainer>("Engine.Loop.Container");
                return container.Size > 0;
            });
    }
}

internal static class LoopStrategyRegistration
{
    internal static void Publish(string key, Func<bool> strategy) => new DependencyRegistrationCommand(
        new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal)
        {
            [key] = args => args.Length == 0 ? strategy() : throw new ArgumentException("Expected no arguments.", nameof(args))
        }).Execute();
}
