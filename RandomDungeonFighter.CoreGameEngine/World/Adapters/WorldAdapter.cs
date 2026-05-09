using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
namespace RandomDungeonFighter.CoreGameEngine.World.Adapters;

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
