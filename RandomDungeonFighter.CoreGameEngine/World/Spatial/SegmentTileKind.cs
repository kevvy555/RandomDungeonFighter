using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Spatial;

/// <summary>
/// Base material kind used by the compositional generation pipeline.
/// Regions paint these values into a <see cref="SegmentTileBuffer"/> during
/// the outermost-to-innermost painter's algorithm pass.
/// </summary>
public enum SegmentTileKind : byte
{
    /// <summary>Empty void — outside any celestial body.</summary>
    Space = 0,

    /// <summary>Solid rock — inside a celestial body but not carved.</summary>
    Rock = 1,

    /// <summary>Carved / walkable — opened by a dungeon or surface feature.</summary>
    Open = 2,
}
