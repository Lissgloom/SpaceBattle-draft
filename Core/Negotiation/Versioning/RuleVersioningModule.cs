using SpaceBattle.Lib;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Versioning
{
    public sealed class RuleVersioningModule : IRulesModule
    {
        public void Register()
        {
            // Регистрируем менеджер, который принимает схему
            IoC.Register("Rules.Versioning.Manager", args =>
            {
                var initialSchema = args.Length > 0 && args[0] is RuleSet set 
                    ? set 
                    : throw new System.ArgumentException("Initial schema is required");
                
                return new RuleVersionManager(initialSchema);
            });

            // Регистрируем команду подтверждения, которая берет схему из args
            IoC.Register("Rules.Versioning.Confirm", args =>
            {
                // Создаем менеджер с переданной схемой (или берем уже созданный)
                var schema = args.Length > 0 && args[0] is RuleSet s 
                    ? s 
                    : new RuleSetBuilder().Build(1); // Fallback
                
                var manager = new RuleVersionManager(schema);
                manager.ConfirmCurrent();
                
                return new EmptyCommand();
            });
        }
    }
}
