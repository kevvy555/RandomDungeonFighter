using MineIT.WorldGeneration.Maps.Coastal;
using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Terrain.Height;

internal static class OceanZoneDepthEvaluation
{
    internal static double ResolveTargetSeabedDepthMeters(PlanetDefinition planet, double shoreDistanceMeters)
    {
        if (shoreDistanceMeters <= 0d)
            return 0d;

        var radius = planet.RadiusMeters;
        var ocean = planet.Terrain.Profile.Ocean;

        var intertidalMax = ScaleMeters(CoastalBandDistanceThresholds.IntertidalMaxKilometers, radius);
        var nearshoreMax = ScaleMeters(CoastalBandDistanceThresholds.NearshoreWaterMaxKilometers, radius);
        var shelfMax = ScaleMeters(CoastalBandDistanceThresholds.ContinentalShelfMaxKilometers, radius);
        var shelfBreakMax = ScaleMeters(CoastalBandDistanceThresholds.ShelfBreakMaxKilometers, radius);
        var slopeMax = ScaleMeters(CoastalBandDistanceThresholds.ContinentalSlopeMaxKilometers, radius);

        if (shoreDistanceMeters <= intertidalMax)
        {
            return SmoothLerp(
                0d,
                TerrainTuning.NearshoreWaterMinDepthMeters,
                shoreDistanceMeters / Math.Max(intertidalMax, 1d));
        }

        if (shoreDistanceMeters <= nearshoreMax)
        {
            return SmoothLerp(
                TerrainTuning.NearshoreWaterMinDepthMeters,
                TerrainTuning.NearshoreWaterMaxDepthMeters,
                (shoreDistanceMeters - intertidalMax) / Math.Max(nearshoreMax - intertidalMax, 1d));
        }

        if (shoreDistanceMeters <= shelfMax)
        {
            return SmoothLerp(
                TerrainTuning.NearshoreWaterMaxDepthMeters,
                Math.Min(ocean.ContinentalShelfMaxDepthMeters, TerrainTuning.ContinentalShelfMaxDepthMeters),
                (shoreDistanceMeters - nearshoreMax) / Math.Max(shelfMax - nearshoreMax, 1d));
        }

        if (shoreDistanceMeters <= shelfBreakMax)
        {
            return SmoothLerp(
                Math.Min(ocean.ContinentalShelfMaxDepthMeters, TerrainTuning.ContinentalShelfMaxDepthMeters),
                TerrainTuning.ShelfBreakMaxDepthMeters,
                (shoreDistanceMeters - shelfMax) / Math.Max(shelfBreakMax - shelfMax, 1d));
        }

        if (shoreDistanceMeters <= slopeMax)
        {
            return SmoothLerp(
                TerrainTuning.ShelfBreakMaxDepthMeters,
                ocean.ContinentalSlopeDepthMeters,
                (shoreDistanceMeters - shelfBreakMax) / Math.Max(slopeMax - shelfBreakMax, 1d));
        }

        return ocean.AbyssalPlainBaselineDepthMeters;
    }

    private static double ScaleMeters(double baselineKilometers, double radiusMeters) =>
        CoastalBandDistanceThresholds.ScaleKilometers(baselineKilometers, radiusMeters) * 1_000d;

    private static double SmoothLerp(double start, double end, double t)
    {
        t = Math.Clamp(t, 0d, 1d);
        var smooth = t * t * (3d - (2d * t));
        return start + ((end - start) * smooth);
    }
}
