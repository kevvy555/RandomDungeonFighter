using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal static class MacroCoastalMapEvaluator
{
    internal static CoastalMapEvaluation Evaluate(
        double macroShelfHeightMeters,
        double seaLevelMeters,
        bool enableOceanOpenWater)
    {
        if (!enableOceanOpenWater)
            return new CoastalMapEvaluation(CoastalRealm.Inland, CoastalBand.None);

        var request = new CoastalMapSampleRequest(
            HeightMeters: macroShelfHeightMeters,
            SeaLevelMeters: seaLevelMeters,
            MacroShelfHeightMeters: macroShelfHeightMeters,
            WaterDepthMeters: 0d,
            WaterBodyKind: default,
            EnableOceanOpenWater: enableOceanOpenWater,
            InBasinDepression: false,
            OnBasinRim: false);

        var realm = CoastalRealmClassifier.ClassifyMacro(request);
        var band = CoastalBandClassifier.Classify(realm, request);
        var seaBiome = CoastalBandClassifier.MapSeaBiome(band);
        return new CoastalMapEvaluation(realm, band, seaBiome);
    }
}
