using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

/// <summary>
/// The broad spatial context in which a <see cref="PlacedObject"/> exists.
/// </summary>
public enum PlacedLocationContext
{
    /// <summary>Inside a dungeon floor.</summary>
    Dungeon,

    /// <summary>On a planet or celestial-body surface.</summary>
    Surface,

    /// <summary>In open space between celestial bodies.</summary>
    Space,

    /// <summary>Inside a structure or container volume (e.g., a ship interior).</summary>
    Interior
}
