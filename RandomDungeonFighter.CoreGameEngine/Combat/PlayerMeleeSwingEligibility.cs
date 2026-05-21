using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Engine-agnostic rules for whether the player may start a melee swing.
/// </summary>
public static class PlayerMeleeSwingEligibility
{
    /// <summary>
    /// Returns true when the character has a main-hand weapon or a registered natural body-part attack.
    /// </summary>
    public static bool HasWeaponOrNaturalAttack(
        Character character,
        IPlayerNaturalMeleeAttackSource? naturalMeleeSource)
    {
        if (character.MainHandItemId is not null)
            return true;

        return naturalMeleeSource?.TryGetNaturalAttack(character, out _) == true;
    }
}
