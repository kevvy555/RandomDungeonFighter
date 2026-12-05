using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Maps.Coastal;

public sealed class CoastalMapEvaluator
{
    public CoastalMapEvaluation Evaluate(CoastalMapSampleRequest request)
    {
        if (!request.EnableOceanOpenWater)
            return new CoastalMapEvaluation(CoastalRealm.Inland, CoastalBand.None);

        if (request.OnBasinRim
            || (request.InBasinDepression && request.WaterDepthMeters <= TerrainTuning.DeepWaterDepthMeters))
        {
            var inlandBand = CoastalBandClassifier.Classify(CoastalRealm.Inland, request);
            return new CoastalMapEvaluation(
                CoastalRealm.Inland,
                inlandBand,
                CoastalBandClassifier.MapSeaBiome(inlandBand));
        }

        return MacroCoastalMapEvaluator.Evaluate(
            request.MacroShelfHeightMeters,
            request.SeaLevelMeters,
            request.EnableOceanOpenWater);
    }

    internal static bool IsOpenOceanContext(
        SurfaceWaterBodyKind waterBodyKind,
        double waterDepthMeters,
        bool isBelowSeaLevel) =>
        waterBodyKind is not (SurfaceWaterBodyKind.Lake
            or SurfaceWaterBodyKind.FrozenBasin
            or SurfaceWaterBodyKind.DryBasin)
        && (waterBodyKind == SurfaceWaterBodyKind.Ocean
            || (waterDepthMeters > 0d && isBelowSeaLevel));
}
