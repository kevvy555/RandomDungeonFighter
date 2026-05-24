using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Voxel mining geometry, HP resolution, and surface dig grid mapping for <see cref="GameSessionController"/>.
/// </summary>
public static class GameSessionMiningPolicy
{
    /// <summary>Resolved underground dig target in absolute voxel coordinates.</summary>
    public readonly record struct UndergroundDigTarget(
        SegmentAddress TargetSeg,
        int LocalX,
        int LocalY,
        long AbsX,
        long AbsY,
        long AbsZ,
        bool InsideCrossSection);

    /// <summary>Result of applying damage to a voxel without mutating dig state.</summary>
    public readonly record struct MiningHitComputation(
        double DealtDamage,
        double RemainingHp,
        double RemovedVolumeRaw,
        bool VoxelBroken);

    /// <summary>Surface dig grid coordinates and absolute voxel position.</summary>
    public readonly record struct SurfaceDigGrid(
        long GridPhi,
        long GridTheta,
        long AbsX,
        long AbsY,
        long AbsZ,
        bool AlreadyDug);

    /// <summary>
    /// Full 3D sphere inclusion test for a tile center at the given Z.
    /// </summary>
    public static bool IsTileInsideSphere(
        SphereRegionShape sphere,
        SegmentAddress seg,
        int tileX,
        int tileY,
        int segmentSizeTiles,
        double z)
    {
        var tileSize = 1.0 / segmentSizeTiles;
        var worldX = seg.SegX + (tileX + 0.5) * tileSize;
        var worldY = seg.SegY + (tileY + 0.5) * tileSize;
        var dx = worldX - sphere.CenterX;
        var dy = worldY - sphere.CenterY;
        var dz = z - sphere.CenterZ;
        return (dx * dx + dy * dy + dz * dz) <= (sphere.Radius * sphere.Radius);
    }

    /// <summary>
    /// XY cross-section inclusion at a fixed Z slice (matches ApplyZSliceToMap).
    /// </summary>
    public static bool IsInsideSphereCrossSection(
        SphereRegionShape sphere,
        SegmentAddress seg,
        int localX,
        int localY,
        int segmentSizeTiles,
        double zSliceZ)
    {
        var tileSize = 1.0 / segmentSizeTiles;
        var radiusSq = sphere.Radius * sphere.Radius;
        var dz = zSliceZ - sphere.CenterZ;
        var xyRadiusSq = radiusSq - (dz * dz);
        if (xyRadiusSq < 0)
            return false;

        var worldTileX = seg.SegX + (localX + 0.5) * tileSize;
        var worldTileY = seg.SegY + (localY + 0.5) * tileSize;
        var dx = worldTileX - sphere.CenterX;
        var dy = worldTileY - sphere.CenterY;
        return dx * dx + dy * dy <= xyRadiusSq;
    }

    /// <summary>
    /// Resolves screen tile coordinates to segment-local and absolute voxel addresses.
    /// </summary>
    public static UndergroundDigTarget ResolveUndergroundDigTarget(
        SegmentAddress playerSeg,
        int tileX,
        int tileY,
        int segmentSizeTiles,
        double zSliceZ)
    {
        var segOffsetX = (long)Math.Floor((double)tileX / segmentSizeTiles);
        var segOffsetY = (long)Math.Floor((double)tileY / segmentSizeTiles);
        var localX = tileX - (int)(segOffsetX * segmentSizeTiles);
        var localY = tileY - (int)(segOffsetY * segmentSizeTiles);
        var targetSeg = playerSeg.Offset(segOffsetX, segOffsetY, 0);
        var absX = targetSeg.SegX * segmentSizeTiles + localX;
        var absY = targetSeg.SegY * segmentSizeTiles + localY;
        var absZ = (long)Math.Round(zSliceZ * segmentSizeTiles);
        return new UndergroundDigTarget(targetSeg, localX, localY, absX, absY, absZ, InsideCrossSection: false);
    }

    /// <summary>
    /// Computes damage dealt, remaining HP, and removed volume for one mining swing.
    /// </summary>
    public static MiningHitComputation ComputeMiningHit(
        double damage,
        double oreResistance,
        double currentHp,
        double maxHp)
    {
        var dealt = Math.Min(damage, currentHp);
        var fraction = dealt / oreResistance;
        var removedVolumeRaw = fraction * WorldLayoutConstants.VoxelVolumeCubicMetres;
        var remaining = currentHp - dealt;
        return new MiningHitComputation(dealt, remaining, removedVolumeRaw, remaining <= 0);
    }

    /// <summary>
    /// Maps a surface screen tile to grid phi/theta and absolute voxel coordinates.
    /// </summary>
    public static SurfaceDigGrid ResolveSurfaceDigGrid(
        SphereRegionShape sphere,
        CelestialBodyState digState,
        int segmentSizeTiles,
        double unwrappedPhi,
        double unwrappedTheta,
        int screenTileX,
        int screenTileY)
    {
        var tileUnit = 1.0 / segmentSizeTiles;
        var R = sphere.Radius;
        var centerInt = segmentSizeTiles / 2;
        var angStep = tileUnit / R;
        var playerGridPhi = (long)Math.Floor(unwrappedPhi / angStep);
        var playerGridTheta = (long)Math.Floor(unwrappedTheta / angStep);
        var gridPhi = playerGridPhi + (screenTileX - centerInt);
        var gridTheta = playerGridTheta + (screenTileY - centerInt);
        var alreadyDug = digState.IsSurfaceDug(gridPhi, gridTheta);

        var tilePhi = (gridPhi + 0.5) * angStep;
        var tileTheta = (gridTheta + 0.5) * angStep;
        var sinTT = Math.Sin(tileTheta);
        var sx = sinTT * Math.Cos(tilePhi);
        var sy = sinTT * Math.Sin(tilePhi);
        var sz = Math.Cos(tileTheta);

        var surfX = sphere.CenterX + R * sx;
        var surfY = sphere.CenterY + R * sy;
        var surfZ = sphere.CenterZ + R * sz;
        var worldX = surfX - sx * tileUnit;
        var worldY = surfY - sy * tileUnit;
        var worldZ = surfZ - sz * tileUnit;

        var segX = (long)Math.Floor(worldX);
        var segY = (long)Math.Floor(worldY);
        var localTileX = (int)((worldX - segX) * segmentSizeTiles);
        var localTileY = (int)((worldY - segY) * segmentSizeTiles);
        var absX = segX * segmentSizeTiles + localTileX;
        var absY = segY * segmentSizeTiles + localTileY;
        var absZ = (long)Math.Round(worldZ * segmentSizeTiles);

        return new SurfaceDigGrid(gridPhi, gridTheta, absX, absY, absZ, alreadyDug);
    }

    /// <summary>
    /// Resolves material id from dig state or depth profile before digging.
    /// </summary>
    public static DefinitionId ResolveVoxelMaterialId(
        CelestialBodyState digState,
        SphereRegionShape sphere,
        int segmentSizeTiles,
        long absX,
        long absY,
        long absZ)
    {
        var materialId = digState.GetMaterialId(absX, absY, absZ);
        if (materialId == default && digState.MaterialProfile is { } profile)
            materialId = MaterialResolver.Resolve(profile, sphere, segmentSizeTiles, absX, absY, absZ);
        return materialId;
    }
}
