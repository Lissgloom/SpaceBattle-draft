using System.Reflection;
namespace SpaceBattle.Lib.Negotiation;
public static class CommandRegistrar
{
    public static void RegisterCommands(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        RegisterTypes(assembly.GetTypes().Where(t => t.Namespace == typeof(Schema.ParseRulesCommand).Namespace ||
            t.Namespace == typeof(Validation.ValidateRulesCommand).Namespace || t.Namespace == typeof(Versioning.ConfirmRulesCommand).Namespace));
    }
    public static void RegisterTypes(IEnumerable<Type> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        var registrations = new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal);
        foreach (var type in types.Where(t => t.Name.EndsWith("Command", StringComparison.Ordinal)))
        {
            NegotiationGuard.RejectArgument(!type.IsClass || type.IsAbstract || !typeof(ICommand).IsAssignableFrom(type),
                "Expected a concrete ICommand.");
            var constructors = type.GetConstructors();
            NegotiationGuard.RejectArgument(constructors.Length != 1, "Expected one public constructor.");
            var parameters = constructors[0].GetParameters();
            NegotiationGuard.RejectArgument(parameters.Length != 1 || !parameters[0].ParameterType.IsInterface,
                "Expected one interface parameter.");
            var key = "Rules.Commands." + type.Name[..^"Command".Length];
            var constructor = constructors[0];
            var role = parameters[0].ParameterType;
            NegotiationGuard.RejectArgument(!registrations.TryAdd(key, args => args is [object source] && role.IsInstanceOfType(source)
                ? constructor.Invoke(args)
                : throw new ArgumentException($"Expected one non-null {role.Name} argument.", nameof(args))),
                "Ambiguous command key: " + key);
        }
        new DependencyRegistrationCommand(registrations, rejectExisting: true).Execute();
    }
}
