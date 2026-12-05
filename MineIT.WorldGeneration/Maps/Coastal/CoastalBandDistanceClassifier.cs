using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal static class CoastalBandDistanceClassifier
{
    internal static CoastalMapEvaluation Classify(
        bool isOcean,
        double shoreDistanceKilometers,
        double radiusMeters)
    {
        if (isOcean)
            return ClassifyOcean(shoreDistanceKilometers, radiusMeters);

        return ClassifyLand(shoreDistanceKilometers, radiusMeters);
    }

    private static CoastalMapEvaluation ClassifyOcean(double distanceKm, double radiusMeters)
    {
        if (distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.IntertidalMaxKilometers,
                radiusMeters))
        {
            return new CoastalMapEvaluation(
                CoastalRealm.Coast,
                CoastalBand.IntertidalZone,
                SeaBiome.NearshoreSea);
        }

        var band = distanceKm switch
        {
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.NearshoreWaterMaxKilometers,
                radiusMeters) => CoastalBand.NearshoreWater,
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.ContinentalShelfMaxKilometers,
                radiusMeters) => CoastalBand.ContinentalShelf,
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.ShelfBreakMaxKilometers,
                radiusMeters) => CoastalBand.ShelfBreak,
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.ContinentalSlopeMaxKilometers,
                radiusMeters) => CoastalBand.ContinentalSlope,
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.AbyssalPlainMaxKilometers,
                radiusMeters) => CoastalBand.AbyssalPlain,
            _ => CoastalBand.DeepOcean,
        };

        return new CoastalMapEvaluation(
            CoastalRealm.Ocean,
            band,
            CoastalBandClassifier.MapSeaBiome(band));
    }

    private static CoastalMapEvaluation ClassifyLand(double distanceKm, double radiusMeters)
    {
        if (distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.IntertidalMaxKilometers,
                radiusMeters))
        {
            return new CoastalMapEvaluation(
                CoastalRealm.Coast,
                CoastalBand.IntertidalZone,
                SeaBiome.None);
        }

        if (distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.DryBeachMaxKilometers,
                radiusMeters))
        {
            return new CoastalMapEvaluation(
                CoastalRealm.Coast,
                CoastalBand.DryBeach,
                SeaBiome.None);
        }

        var band = distanceKm switch
        {
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.BackshoreMaxKilometers,
                radiusMeters) => CoastalBand.Backshore,
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.CoastalBacklandMaxKilometers,
                radiusMeters) => CoastalBand.CoastalBackland,
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.CoastalFlatMaxKilometers,
                radiusMeters) => CoastalBand.CoastalFlat,
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.InlandTransitionMaxKilometers,
                radiusMeters) => CoastalBand.InlandTransition,
            _ when distanceKm < CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.InlandMaxKilometers,
                radiusMeters) => CoastalBand.Inland,
            _ => CoastalBand.DeepInland,
        };

        return new CoastalMapEvaluation(
            CoastalRealm.Inland,
            band,
            CoastalBandClassifier.MapSeaBiome(band));
    }
}
