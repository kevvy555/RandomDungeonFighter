using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal static class CoastalBandClassifier
{
    internal static CoastalBand Classify(CoastalRealm realm, CoastalMapSampleRequest request)
    {
        return realm switch
        {
            CoastalRealm.Ocean => ClassifyOceanBand(request),
            CoastalRealm.Coast => ClassifyCoastBand(request),
            CoastalRealm.Inland => ClassifyInlandBand(request),
            _ => CoastalBand.None,
        };
    }

    internal static SeaBiome MapSeaBiome(CoastalBand band) =>
        band switch
        {
            CoastalBand.NearshoreWater => SeaBiome.NearshoreSea,
            CoastalBand.ContinentalShelf or CoastalBand.ShelfBreak => SeaBiome.ContinentalShelfSea,
            CoastalBand.ContinentalSlope => SeaBiome.OpenOcean,
            CoastalBand.AbyssalPlain => SeaBiome.DeepOcean,
            CoastalBand.DeepOcean => SeaBiome.ExtremeSea,
            _ => SeaBiome.None,
        };

    private static CoastalBand ClassifyOceanBand(CoastalMapSampleRequest request)
    {
        var depth = Math.Max(0d, request.SeaLevelMeters - request.MacroShelfHeightMeters);
        if (depth < TerrainTuning.NearshoreWaterMinDepthMeters)
            return CoastalBand.None;

        if (depth < TerrainTuning.NearshoreWaterMaxDepthMeters)
            return CoastalBand.NearshoreWater;
        if (depth < TerrainTuning.ContinentalShelfMaxDepthMeters)
            return CoastalBand.ContinentalShelf;
        if (depth < TerrainTuning.ShelfBreakMaxDepthMeters)
            return CoastalBand.ShelfBreak;
        if (depth < TerrainTuning.ContinentalSlopeMaxDepthMeters)
            return CoastalBand.ContinentalSlope;
        if (depth < TerrainTuning.AbyssalPlainMaxDepthMeters)
            return CoastalBand.AbyssalPlain;

        return CoastalBand.DeepOcean;
    }

    private static CoastalBand ClassifyCoastBand(CoastalMapSampleRequest request)
    {
        var elevation = request.MacroShelfHeightMeters - request.SeaLevelMeters;
        if (IsInRange(elevation, TerrainTuning.IntertidalMinElevationMeters, TerrainTuning.IntertidalMaxElevationMeters))
            return CoastalBand.IntertidalZone;
        if (IsInRange(elevation, TerrainTuning.DryBeachMinElevationMeters, TerrainTuning.DryBeachMaxElevationMeters))
            return CoastalBand.DryBeach;

        return CoastalBand.None;
    }

    private static CoastalBand ClassifyInlandBand(CoastalMapSampleRequest request)
    {
        var elevation = request.MacroShelfHeightMeters - request.SeaLevelMeters;
        if (IsInRange(elevation, TerrainTuning.BackshoreMinElevationMeters, TerrainTuning.BackshoreMaxElevationMeters))
            return CoastalBand.Backshore;
        if (IsInRange(elevation, TerrainTuning.CoastalBacklandMinElevationMeters, TerrainTuning.CoastalBacklandMaxElevationMeters))
            return CoastalBand.CoastalBackland;
        if (IsInRange(elevation, TerrainTuning.CoastalFlatMinElevationMeters, TerrainTuning.CoastalFlatMaxElevationMeters))
            return CoastalBand.CoastalFlat;
        if (IsInRange(elevation, TerrainTuning.InlandTransitionMinElevationMeters, TerrainTuning.InlandTransitionMaxElevationMeters))
            return CoastalBand.InlandTransition;
        if (IsInRange(elevation, TerrainTuning.InlandMinElevationMeters, TerrainTuning.InlandMaxElevationMeters))
            return CoastalBand.Inland;
        if (elevation >= TerrainTuning.DeepInlandMinElevationMeters)
            return CoastalBand.DeepInland;

        return CoastalBand.None;
    }

    private static bool IsInRange(double value, double minInclusive, double maxExclusive) =>
        value >= minInclusive && value < maxExclusive;
}
