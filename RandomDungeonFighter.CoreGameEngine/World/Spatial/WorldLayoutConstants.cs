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
    /// <summary>
    /// Metres along one dungeon grid cell edge (same as definition length to tile conversion for reach, hitboxes, etc.).
    /// Mining and resource chunks use <see cref="VoxelVolumeCubicMetres"/> for SI volume per cell.
    /// </summary>
    public const float DefinitionMetresPerWorldTile = 0.5f;

    /// <summary>SI volume in m³ of one full dungeon voxel (cube with edge <see cref="DefinitionMetresPerWorldTile"/>).</summary>
    public static double VoxelVolumeCubicMetres
    {
        get
        {
            var e = (double)DefinitionMetresPerWorldTile;
            return e * e * e;
        }
    }
}
