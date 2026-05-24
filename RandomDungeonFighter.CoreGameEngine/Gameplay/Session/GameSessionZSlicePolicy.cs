using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Z-slice density-map tile classification for <see cref="GameSessionController.ApplyZSliceToMapAtZ"/>.
/// </summary>
public static class GameSessionZSlicePolicy
{
    /// <summary>Density-map values produced for one tile at a Z slice.</summary>
    public readonly record struct ZSliceTileValues(
        float Density,
        byte TileType,
        byte Direction,
        byte Marker,
        int StructureId,
        DefinitionId MaterialId);

    /// <summary>
    /// True when the tile center lies inside the sphere cross-section at <paramref name="sliceZ"/>.
    /// </summary>
    public static bool IsInsideSphereCrossSection(
        SphereRegionShape sphere,
        double tileWorldX,
        double tileWorldY,
        double sliceZ)
    {
        var radiusSq = sphere.Radius * sphere.Radius;
        var dz = sliceZ - sphere.CenterZ;
        var xyRadiusSq = radiusSq - (dz * dz);
        var dx = tileWorldX - sphere.CenterX;
        var dy = tileWorldY - sphere.CenterY;
        return (dx * dx + dy * dy) <= xyRadiusSq;
    }

    /// <summary>
    /// Classifies a single map tile for underground or surface/legacy Z-slice projection.
    /// </summary>
    public static ZSliceTileValues ClassifyTile(
        bool undergroundMode,
        SphereRegionShape sphere,
        int mapSize,
        SegmentAddress segAddr,
        int tileX,
        int tileY,
        double sliceZ,
        CelestialBodyState? digState)
    {
        var tileSize = 1.0 / mapSize;
        var tileWorldX = segAddr.SegX + (tileX + 0.5) * tileSize;
        var tileWorldY = segAddr.SegY + (tileY + 0.5) * tileSize;
        var insideSphere = IsInsideSphereCrossSection(sphere, tileWorldX, tileWorldY, sliceZ);
        var absZ = (long)Math.Round(sliceZ * mapSize);

        if (undergroundMode && digState is not null)
            return ClassifyUndergroundTile(sphere, mapSize, segAddr, tileX, tileY, absZ, insideSphere, digState);

        return new ZSliceTileValues(
            insideSphere ? -1f : 1f,
            (byte)(insideSphere ? VoxelTileType.Floor : VoxelTileType.Rock),
            255,
            0,
            -1,
            default);
    }

    private static ZSliceTileValues ClassifyUndergroundTile(
        SphereRegionShape sphere,
        int mapSize,
        SegmentAddress segAddr,
        int tileX,
        int tileY,
        long absZ,
        bool insideSphere,
        CelestialBodyState digState)
    {
        var absX = segAddr.SegX * mapSize + tileX;
        var absY = segAddr.SegY * mapSize + tileY;

        if (!insideSphere && !digState.IsDug(absX, absY, absZ))
        {
            return new ZSliceTileValues(
                1f,
                (byte)VoxelTileType.OutsideSphere,
                255,
                0,
                -1,
                default);
        }

        var tileType = ResolveUndergroundTileType(digState, absX, absY, absZ);
        var density = tileType == VoxelTileType.Rock ? 1f : -1f;
        var matId = digState.GetMaterialId(absX, absY, absZ);
        if (matId == default
            && (tileType == VoxelTileType.Rock || tileType == VoxelTileType.Floor)
            && digState.MaterialProfile is { } resolveProfile)
        {
            matId = MaterialResolver.Resolve(resolveProfile, sphere, mapSize, absX, absY, absZ);
        }

        return new ZSliceTileValues(
            density,
            (byte)tileType,
            digState.GetDirection(absX, absY, absZ),
            digState.GetMarker(absX, absY, absZ),
            digState.GetStructureId(absX, absY, absZ),
            matId);
    }

    private static VoxelTileType ResolveUndergroundTileType(CelestialBodyState digState, long absX, long absY, long absZ)
    {
        if (digState.IsStairs(absX, absY, absZ))
            return VoxelTileType.Stairs;
        if (digState.IsShaft(absX, absY, absZ))
            return VoxelTileType.Shaft;
        if (digState.IsDoor(absX, absY, absZ))
            return VoxelTileType.Door;
        if (digState.IsJunction(absX, absY, absZ))
        {
            return digState.GetJunctionSubtype(absX, absY, absZ) switch
            {
                0 => VoxelTileType.JunctionCross,
                1 => VoxelTileType.JunctionT,
                2 => VoxelTileType.JunctionRight,
                3 => VoxelTileType.JunctionLeft,
                4 => VoxelTileType.JunctionStairs,
                5 => VoxelTileType.JunctionDeadEnd,
                6 => VoxelTileType.JunctionEntrance,
                7 => VoxelTileType.JunctionRoomStairs,
                8 => VoxelTileType.JunctionStairs,
                _ => VoxelTileType.Corridor,
            };
        }

        if (digState.IsCorridor(absX, absY, absZ))
            return VoxelTileType.Corridor;
        if (digState.IsRoom(absX, absY, absZ))
            return VoxelTileType.Room;
        if (digState.IsDug(absX, absY, absZ))
            return VoxelTileType.Floor;

        return VoxelTileType.Rock;
    }
}
