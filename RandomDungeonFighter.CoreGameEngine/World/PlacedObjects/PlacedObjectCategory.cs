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
/// Categorises the type of object represented by a <see cref="PlacedObject"/>.
/// Flags allow a single object to belong to multiple categories (e.g., a wearable container).
/// </summary>
[System.Flags]
public enum PlacedObjectCategory
{
    None      = 0,
    Material  = 1 << 0,
    BodyPart  = 1 << 1,
    Item      = 1 << 2,
    Container = 1 << 3,
    Debris    = 1 << 4
}
