using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.World.Generation;

/// <summary>
/// Resolves which solid rock material shows through erosion holes while mining.
/// Uses the undug voxel one step below on abs Z (world down).
/// </summary>
public static class RockRevealMaterialResolver
{
    /// <summary>
    /// Returns the material of the solid voxel directly below the mined face.
    /// Falls back to the current voxel when below is dug, outside the sphere, or has no material.
    /// </summary>
    public static DefinitionId Resolve(
        CelestialBodyState digState,
        SphereRegionShape sphere,
        int segSize,
        long absX,
        long absY,
        long absZ)
    {
        if (TryGetUndugRockMaterial(digState, sphere, segSize, absX, absY, absZ + 1, out var below))
            return below;

        return ResolveAtVoxel(digState, sphere, segSize, absX, absY, absZ);
    }

    private static bool TryGetUndugRockMaterial(
        CelestialBodyState digState,
        SphereRegionShape sphere,
        int segSize,
        long absX,
        long absY,
        long absZ,
        out DefinitionId materialId)
    {
        materialId = default;
        if (digState.IsDug(absX, absY, absZ))
            return false;

        var tileStep = 1.0 / segSize;
        var worldX = (absX + 0.5) * tileStep;
        var worldY = (absY + 0.5) * tileStep;
        var worldZ = (absZ + 0.5) * tileStep;
        var dx = worldX - sphere.CenterX;
        var dy = worldY - sphere.CenterY;
        var dz = worldZ - sphere.CenterZ;
        var radiusSq = sphere.Radius * sphere.Radius;
        if (dx * dx + dy * dy + dz * dz > radiusSq)
            return false;

        materialId = ResolveAtVoxel(digState, sphere, segSize, absX, absY, absZ);
        return materialId != default;
    }

    private static DefinitionId ResolveAtVoxel(
        CelestialBodyState digState,
        SphereRegionShape sphere,
        int segSize,
        long absX,
        long absY,
        long absZ)
    {
        var materialId = digState.GetMaterialId(absX, absY, absZ);
        if (materialId == default && digState.MaterialProfile is { } profile)
            materialId = MaterialResolver.Resolve(profile, sphere, segSize, absX, absY, absZ);
        return materialId;
    }
}
