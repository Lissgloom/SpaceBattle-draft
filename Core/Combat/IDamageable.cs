namespace SpaceBattle.Lib;

public interface IDamageable { int Health { get; set; } int Damage { get; } bool IsActive { get; set; } }
