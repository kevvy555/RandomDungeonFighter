using System;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Player;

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
