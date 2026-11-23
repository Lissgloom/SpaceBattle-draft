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
            var commandTypes = assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract 
                    && typeof(ICommand).IsAssignableFrom(t)
                    && t.Name.EndsWith("Command"));

            foreach (var type in commandTypes)
            {
                var key = "Commands." + type.Name;
                IoC.Register(key, args => Activator.CreateInstance(type, args)!);
            }
        }
    }
}

