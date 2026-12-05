using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal static class CoastalRealmClassifier
{
    internal static CoastalRealm Classify(CoastalMapSampleRequest request) =>
        ShouldForceInland(request) ? CoastalRealm.Inland : ClassifyMacro(request);

    internal static CoastalRealm ClassifyMacro(CoastalMapSampleRequest request)
    {
        if (!request.EnableOceanOpenWater)
            return CoastalRealm.Inland;

        var macroElevationAboveSea = request.MacroShelfHeightMeters - request.SeaLevelMeters;
        var macroAdjacent = IsMacroOceanAdjacent(request.MacroShelfHeightMeters, request.SeaLevelMeters);
        var macroSubmerged = request.MacroShelfHeightMeters < request.SeaLevelMeters;

        if (macroSubmerged)
        {
            if (macroAdjacent
                && IsInRange(
                    macroElevationAboveSea,
                    TerrainTuning.IntertidalMinElevationMeters,
                    TerrainTuning.IntertidalMaxElevationMeters))
                return CoastalRealm.Coast;

            return CoastalRealm.Ocean;
        }

        if (macroAdjacent
            && IsInRange(
                macroElevationAboveSea,
                TerrainTuning.IntertidalMinElevationMeters,
                TerrainTuning.DryBeachMaxElevationMeters))
            return CoastalRealm.Coast;

        return CoastalRealm.Inland;
    }

    private static bool ShouldForceInland(CoastalMapSampleRequest request) =>
        request.OnBasinRim
        || (request.InBasinDepression && request.WaterDepthMeters <= TerrainTuning.DeepWaterDepthMeters);

    private static bool IsMacroOceanAdjacent(double macroShelfHeightMeters, double seaLevelMeters) =>
        Math.Abs(macroShelfHeightMeters - seaLevelMeters) <= TerrainTuning.MacroMarginAdjacencyMeters;

    private static bool IsInRange(double value, double minInclusive, double maxExclusive) =>
        value >= minInclusive && value < maxExclusive;
}
