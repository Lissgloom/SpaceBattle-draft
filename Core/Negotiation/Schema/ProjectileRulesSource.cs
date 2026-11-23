using System.Collections.Generic;

namespace SpaceBattle.Lib.Negotiation.Schema;

// Базовые правила стрельбы. Границы совпадают с текущим RuleSchema игрового ядра (ProjectileSpeed 0.1..10, Damage 1..100).
public sealed class ProjectileRulesSource : IRuleDefinitionSource
{
    public IEnumerable<RuleDefinition> Definitions { get; } = new[]
    {
        new RuleDefinition("ProjectileSpeed", RuleKind.Number, Required: true, Min: 0.1, Max: 10.0),
        new RuleDefinition("ProjectileDamage", RuleKind.Integer, Required: true, Min: 1, Max: 100),
        new RuleDefinition("HasWeapon", RuleKind.Boolean, Required: true)
    };
}


