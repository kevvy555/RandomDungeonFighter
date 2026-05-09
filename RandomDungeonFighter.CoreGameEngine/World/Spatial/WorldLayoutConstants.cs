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
/// Converts item / part definition lengths (metres, same as <see cref="RandomDungeonFighter.CoreGameEngine.Physical.PhysicalBase"/>) to world tiles
/// for reach, melee hitboxes, and layout that is expressed in dungeon tiles.
/// </summary>
public static class WorldLayoutConstants
{
    /// <summary>Metres along one world tile edge for definition length to tile conversion (e.g. 0.5 m per tile).</summary>
    public const float DefinitionMetresPerWorldTile = 0.5f;
}
