using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Terrain.Hydrology;

/// <summary>
/// Dry beach band candidacy for Step 4 surface-feature scoring (Rule 1 P0).
/// </summary>
internal static class BeachCandidateEvaluator
{
    private const double BeachMaxSlope = 0.12d;

    public static bool Evaluate(
        double slopeMeters,
        double waterDepthMeters,
        SurfaceLandform landform,
        CoastalRealm coastalRealm,
        CoastalBand coastalBand)
    {
        if (waterDepthMeters > TerrainTuning.DeepWaterDepthMeters)
            return false;

        if (landform is not (SurfaceLandform.Plains or SurfaceLandform.Coast))
            return false;

        if (coastalRealm != CoastalRealm.Coast)
            return false;

        return coastalBand is CoastalBand.DryBeach or CoastalBand.IntertidalZone
            && slopeMeters <= BeachMaxSlope;
    }
}
