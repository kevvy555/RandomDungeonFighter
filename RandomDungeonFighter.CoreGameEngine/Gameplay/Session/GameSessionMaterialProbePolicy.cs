using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Screen-tile to absolute voxel coordinates for material peek (mining preview).
/// </summary>
public static class GameSessionMaterialProbePolicy
{
    public static (long AbsX, long AbsY, long AbsZ) ResolveUndergroundPeekCoords(
        SegmentAddress playerSegment,
        int screenTileX,
        int screenTileY,
        int segmentSizeTiles,
        double zSliceZ)
    {
        var segOffsetX = (long)Math.Floor((double)screenTileX / segmentSizeTiles);
        var segOffsetY = (long)Math.Floor((double)screenTileY / segmentSizeTiles);
        var localX = screenTileX - (int)(segOffsetX * segmentSizeTiles);
        var localY = screenTileY - (int)(segOffsetY * segmentSizeTiles);
        var targetSeg = playerSegment.Offset(segOffsetX, segOffsetY, 0);
        return (
            targetSeg.SegX * segmentSizeTiles + localX,
            targetSeg.SegY * segmentSizeTiles + localY,
            (long)Math.Round(zSliceZ * segmentSizeTiles));
    }

    public static DefinitionId PeekMaterialAtTile(
        SphereRegionShape sphere,
        CelestialBodyState digState,
        int segmentSizeTiles,
        int screenTileX,
        int screenTileY,
        bool underground,
        SegmentAddress playerSegment,
        double zSliceZ,
        double unwrappedPhi,
        double unwrappedTheta)
    {
        long absX;
        long absY;
        long absZ;

        if (underground)
        {
            (absX, absY, absZ) = ResolveUndergroundPeekCoords(
                playerSegment, screenTileX, screenTileY, segmentSizeTiles, zSliceZ);
        }
        else
        {
            var grid = GameSessionMiningPolicy.ResolveSurfaceDigGrid(
                sphere, digState, segmentSizeTiles, unwrappedPhi, unwrappedTheta, screenTileX, screenTileY);
            absX = grid.AbsX;
            absY = grid.AbsY;
            absZ = grid.AbsZ;
        }

        return GameSessionMiningPolicy.ResolveVoxelMaterialId(
            digState, sphere, segmentSizeTiles, absX, absY, absZ);
    }
}
