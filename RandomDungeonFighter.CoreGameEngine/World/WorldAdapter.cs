using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.World;

/// <summary>
/// Maps between data models (<see cref="Models.Character"/>) and simulation entities
/// (<see cref="CharacterEntity"/>). Used when entering or leaving a dungeon.
/// </summary>
public static class WorldAdapter
{
    /// <summary>
    /// Creates a <see cref="CharacterEntity"/> positioned at the given spawn point.
    /// </summary>
    public static CharacterEntity CreateEntity(EntityId characterId, float startX, float startY)
    {
        return new CharacterEntity(characterId, startX, startY);
    }
}
