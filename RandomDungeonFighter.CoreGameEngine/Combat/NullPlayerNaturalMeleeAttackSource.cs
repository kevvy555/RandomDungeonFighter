using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>Default implementation: natural body-part melee is not available yet.</summary>
public sealed class NullPlayerNaturalMeleeAttackSource : IPlayerNaturalMeleeAttackSource
{
    public static readonly NullPlayerNaturalMeleeAttackSource Instance = new();

    public bool TryGetNaturalAttack(Character character, out NaturalMeleeAttackDescriptor attack)
    {
        attack = default;
        return false;
    }
}
