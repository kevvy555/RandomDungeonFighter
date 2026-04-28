using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.World;

/// <summary>
/// Maps between data models (<see cref="Creatures.Characters.Character"/>) and simulation entities.
/// Used when entering or leaving a dungeon.
/// </summary>
public static class WorldAdapter
{
    /// <summary>
    /// Creates a <see cref="PlaceholderEntity"/> positioned at the given spawn point
    /// within the origin segment. Used when a lightweight spatial stand-in is needed.
    /// </summary>
    public static PlaceholderEntity CreateEntity(EntityId characterId, float startX, float startY)
    {
        return new PlaceholderEntity(characterId, startX, startY);
    }

    /// <summary>
    /// Creates a <see cref="PlaceholderEntity"/> at an explicit universal position.
    /// </summary>
    public static PlaceholderEntity CreateEntity(EntityId characterId, SpatialCoordinate position)
    {
        return new PlaceholderEntity(characterId, position);
    }
}
