using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Optional source of non-weapon player melee (fist, foot, head, etc.). Not implemented yet; default returns false.
/// </summary>
public interface IPlayerNaturalMeleeAttackSource
{
    bool TryGetNaturalAttack(Character character, out NaturalMeleeAttackDescriptor attack);
}
