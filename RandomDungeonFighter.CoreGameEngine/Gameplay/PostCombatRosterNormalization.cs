using System;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>
/// Normalizes a roster character after a training-style combat session so they remain
/// selectable in menus (clears death flag, ensures positive health).
/// </summary>
public static class PostCombatRosterNormalization
{
    /// <summary>
    /// Clears <see cref="Character.IsDead"/> and clamps health into a valid range for the roster.
    /// </summary>
    public static void Apply(Character character)
    {
        if (character is null) throw new ArgumentNullException(nameof(character));

        character.IsDead = false;
        if (character.DeathState is not null)
            character.DeathState.IsDead = false;

        var max = Math.Max(1f, character.MaxHealth);
        character.MaxHealth = max;

        var h = character.Health;
        if (float.IsNaN(h) || h <= 0f)
            character.Health = 1f;
        else if (h > max)
            character.Health = max;
    }
}
