using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Resolves which material a voxel should be made of based on its position
/// within a celestial body and the body's <see cref="BodyMaterialProfile"/>.
/// </summary>
public static class MaterialResolver
{
    /// <summary>
    /// Determines the material for a voxel at the given absolute tile position.
    /// Uses the depth fraction (0 = surface, 1 = centre) to select the matching
    /// <see cref="DepthBand"/> from the profile.
    /// </summary>
    /// <param name="profile">Material profile for the celestial body.</param>
    /// <param name="sphere">The sphere region shape defining the body geometry.</param>
    /// <param name="segSize">Segment size in tiles.</param>
    /// <param name="absX">Absolute tile X coordinate.</param>
    /// <param name="absY">Absolute tile Y coordinate.</param>
    /// <param name="absZ">Absolute tile Z coordinate.</param>
    /// <returns>The <see cref="DefinitionId"/> of the material at this position.</returns>
    public static DefinitionId Resolve(
        BodyMaterialProfile profile,
        SphereRegionShape sphere,
        int segSize,
        long absX, long absY, long absZ)
    {
        var depthFraction = ComputeDepthFraction(sphere, segSize, absX, absY, absZ);

        // Walk depth bands to find a match
        var bands = profile.DepthBands;
        for (var i = 0; i < bands.Count; i++)
        {
            var band = bands[i];
            if (depthFraction >= band.MinDepthPercent && depthFraction < band.MaxDepthPercent)
                return band.PrimaryMaterialId;
        }

        // No band matched — use the body's default material
        return profile.DefaultMaterialId;
    }

    /// <summary>
    /// Computes the depth fraction for a voxel position: 0 = on the surface, 1 = at the centre.
    /// Values outside the sphere are clamped to the 0–1 range.
    /// </summary>
    public static float ComputeDepthFraction(
        SphereRegionShape sphere, int segSize,
        long absX, long absY, long absZ)
    {
        // Convert absolute tile coords back to world coords
        var worldX = (absX + 0.5) / segSize;
        var worldY = (absY + 0.5) / segSize;
        var worldZ = (absZ + 0.5) / segSize;

        var dx = worldX - sphere.CenterX;
        var dy = worldY - sphere.CenterY;
        var dz = worldZ - sphere.CenterZ;
        var distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);

        if (sphere.Radius <= 0) return 1f;

        // depthFraction: 0 = surface, 1 = centre
        var fraction = 1.0 - (distance / sphere.Radius);
        return (float)Math.Clamp(fraction, 0.0, 1.0);
    }
}
