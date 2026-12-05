using System;
using MineIT.WorldGeneration.Terrain.Features.Shared;

namespace MineIT.WorldGeneration.Terrain.Decoration.Rocks;

/// <summary>
/// Generates morphological properties (size, rotation, mesh variant) for a rock.
/// </summary>
public static class RockMorphologySampler
{
    public static RockMorphology Sample(ref int seed, RockSubtypeProfile profile)
    {
        // 1. Size roll (log-biased)
        var u1 = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
        var t = Math.Pow(u1, profile.SizeBias);
        var size = profile.MinSizeMeters + (t * (profile.MaxSizeMeters - profile.MinSizeMeters));
        size = Math.Clamp(size, profile.MinSizeMeters, profile.MaxSizeMeters);

        // 2. Yaw roll
        var u2 = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
        var yaw = u2 * Math.PI * 2d;

        // 3. Variant selection
        var variantRoll = SurfaceFeatureRegionGrid.NextUnitRandom(ref seed);
        var isVariantB = variantRoll >= 0.5d;

        var meshVariant = profile.ShapeFamily switch
        {
            RockShapeFamily.Angular => isVariantB ? RockMeshVariant.AngularSharp : RockMeshVariant.AngularBlocky,
            RockShapeFamily.Rounded => isVariantB ? RockMeshVariant.RoundedLumpy : RockMeshVariant.RoundedSmooth,
            RockShapeFamily.Slab => isVariantB ? RockMeshVariant.SlabWedge : RockMeshVariant.SlabFlat,
            RockShapeFamily.Jagged => isVariantB ? RockMeshVariant.AngularSharp : RockMeshVariant.AngularBlocky, // Fallback for P1
            _ => RockMeshVariant.AngularBlocky
        };

        return new RockMorphology(size, yaw, meshVariant);
    }
}
