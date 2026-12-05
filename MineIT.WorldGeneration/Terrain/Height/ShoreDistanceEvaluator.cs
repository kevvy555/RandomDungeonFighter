using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Maps.Coastal;
using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Terrain.Height;

internal static class ShoreDistanceEvaluator
{
    internal static double EvaluateSeawardDistanceMeters(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double macroShelfHeightMeters,
        double seaLevelMeters)
    {
        var macroSubSea = seaLevelMeters - macroShelfHeightMeters;
        if (macroSubSea <= 0d)
            return 0d;

        var analyticMeters = EvaluateAnalyticDistanceMeters(
            planet,
            unitDirection,
            macroSubSea,
            CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.ContinentalSlopeMaxKilometers,
                planet.RadiusMeters) * 1_000d);

        var bakedMeters = TryGetBakedSeawardDistanceMeters(planet, unitDirection);
        if (bakedMeters <= 0d)
            return analyticMeters;

        return BlendNearAndFar(
            analyticMeters,
            bakedMeters,
            CoastalBandDistanceThresholds.ScaleKilometers(
                TerrainTuning.CoastalShoreDistanceBlendStartKilometers,
                planet.RadiusMeters) * 1_000d,
            CoastalBandDistanceThresholds.ScaleKilometers(
                TerrainTuning.CoastalShoreDistanceBlendEndKilometers,
                planet.RadiusMeters) * 1_000d);
    }

    internal static double EvaluateLandwardDistanceMeters(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double macroShelfHeightMeters,
        double seaLevelMeters)
    {
        var macroAboveSea = macroShelfHeightMeters - seaLevelMeters;
        if (macroAboveSea <= 0d)
            return 0d;

        // Cap far enough inland that callers (beach ramp, talus) can distinguish backshore
        // from continental interior. Beach-ramp gating uses BackshoreMaxKilometers separately.
        return EvaluateAnalyticDistanceMeters(
            planet,
            unitDirection,
            macroAboveSea,
            CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.CoastalFlatMaxKilometers,
                planet.RadiusMeters) * 1_000d);
    }

    private static double EvaluateAnalyticDistanceMeters(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double macroOffsetMeters,
        double maxDistanceMeters)
    {
        var gradient = EvaluateMacroShelfGradientMetersPerMeter(planet, unitDirection);
        gradient = Math.Max(gradient, TerrainTuning.CoastalShoreDistanceMinGradient);
        return Math.Min(macroOffsetMeters / gradient, maxDistanceMeters);
    }

    private static double EvaluateMacroShelfGradientMetersPerMeter(PlanetDefinition planet, Vector3D unitDirection)
    {
        var address = CubeSphereProjection.FromUnitSphere(unitDirection);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);
        var spacing = TerrainTuning.CoastalShoreDistanceGradientSpacingMeters;
        var center = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, unitDirection);

        var east = SampleMacroShelfAtLocal(planet, OffsetLocal(local, spacing, 0d));
        var west = SampleMacroShelfAtLocal(planet, OffsetLocal(local, -spacing, 0d));
        var north = SampleMacroShelfAtLocal(planet, OffsetLocal(local, 0d, spacing));
        var south = SampleMacroShelfAtLocal(planet, OffsetLocal(local, 0d, -spacing));

        var dhdx = (east - west) / (2d * spacing);
        var dhdz = (north - south) / (2d * spacing);
        return Math.Sqrt((dhdx * dhdx) + (dhdz * dhdz));
    }

    private static double SampleMacroShelfAtLocal(PlanetDefinition planet, SurfaceFeatureLocalCoordinates local)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        return TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, unitDirection);
    }

    private static SurfaceFeatureLocalCoordinates OffsetLocal(
        SurfaceFeatureLocalCoordinates local,
        double eastMeters,
        double northMeters) =>
        new(local.Face, local.LocalXMeters + eastMeters, local.LocalZMeters + northMeters);

    private static double TryGetBakedSeawardDistanceMeters(PlanetDefinition planet, Vector3D unitDirection)
    {
        var map = planet.ResolvedDistanceBandMap;
        if (map.IsEmpty)
            return 0d;

        var address = CubeSphereProjection.FromUnitSphere(unitDirection);
        return map.Sample(address).ShoreDistanceKilometers * 1_000d;
    }

    private static double BlendNearAndFar(
        double analyticMeters,
        double bakedMeters,
        double blendStartMeters,
        double blendEndMeters)
    {
        if (blendEndMeters <= blendStartMeters)
            return Math.Max(analyticMeters, bakedMeters);

        var blend = SmoothRamp(analyticMeters, blendStartMeters, blendEndMeters);
        var farTarget = Math.Max(analyticMeters, bakedMeters);
        return analyticMeters + ((farTarget - analyticMeters) * blend);
    }

    private static double SmoothRamp(double value, double start, double end)
    {
        if (end <= start)
            return value >= end ? 1d : 0d;

        var t = (value - start) / (end - start);
        t = Math.Clamp(t, 0d, 1d);
        return t * t * (3d - (2d * t));
    }
}
