using System;
using System.Linq;
using System.Reflection;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Infrastructure;

namespace SpaceBattle.Lib.Negotiation
{
    public static class CommandRegistrar
    {
        public static void RegisterCommands(Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(assembly);
            var commandTypes = assembly.GetTypes().Where(t => t.Namespace == typeof(Schema.ParseRulesCommand).Namespace || t.Namespace == typeof(Validation.ValidateRulesCommand).Namespace || t.Namespace == typeof(Versioning.ConfirmRulesCommand).Namespace)
                .Where(t => t.IsClass && !t.IsAbstract 
                    && typeof(ICommand).IsAssignableFrom(t)
                    && t.Name.EndsWith("Command"));

            foreach (var type in commandTypes)
            {
                var key = "Rules.Commands." + type.Name[..^"Command".Length];
                IoC.Resolve<ICommand>("IoC.Register", key, args => Activator.CreateInstance(type, args)!).Execute();
            }
        }
    }
}

