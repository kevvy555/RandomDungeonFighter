using MineIT.WorldGeneration.Maps.Coastal;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Terrain.Height;

internal static class OceanBathymetryEvaluation
{
    private const double BoundaryInfluenceAngularThreshold = 0.06d;

    internal static double EvaluateMultiZone(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double subSeaDepthMeters,
        double macroShelfHeightMeters,
        double seaLevelMeters,
        TerrainGenerationFeatureFlags flags)
    {
        var profile = planet.Terrain.Profile;
        var ocean = profile.Ocean;
        var maxDepth = ocean.OceanMaxRockyDepthMeters;
        if (maxDepth <= 0d || subSeaDepthMeters <= 0d)
            return 0d;

        var shoreDistanceMeters = ShoreDistanceEvaluator.EvaluateSeawardDistanceMeters(
            planet,
            unitDirection,
            macroShelfHeightMeters,
            seaLevelMeters);
        var targetDepth = OceanZoneDepthEvaluation.ResolveTargetSeabedDepthMeters(planet, shoreDistanceMeters);
        var zoneCarve = Math.Max(0d, targetDepth - subSeaDepthMeters);

        var plainContribution = 0d;
        if (flags.EnableOceanAbyssalPlain)
        {
            var slopeMaxMeters = CoastalBandDistanceThresholds.ScaleKilometers(
                CoastalBandDistanceThresholds.ContinentalSlopeMaxKilometers,
                planet.RadiusMeters) * 1_000d;
            if (shoreDistanceMeters >= slopeMaxMeters)
            {
                var seed = planet.Terrain.Seed;
                var radius = planet.RadiusMeters;
                var warped = TerrainNoiseSampler.Warp(unitDirection, radius, seed, profile);
                var abyssNoise = Normalize01(TerrainNoiseSampler.SampleFractalNoise(
                    warped,
                    radius,
                    ocean.AbyssalNoiseWavelengthMeters,
                    octaves: 3,
                    persistence: 0.55,
                    lacunarity: 2.0,
                    seed + 881));
                var abyssBlend = SmoothRamp(
                    shoreDistanceMeters,
                    slopeMaxMeters,
                    slopeMaxMeters * 1.5d);
                plainContribution = abyssNoise * maxDepth * 0.12d * abyssBlend;
            }
        }

        var ridgeUplift = 0d;
        var trenchCarve = 0d;
        var layout = planet.TectonicLayout;
        var segment = layout.GetNearestBoundaryContext(unitDirection);
        if (flags.EnableOceanTectonicBathymetry
            && segment is not null
            && TectonicPlateLayout.AngularDistanceToBoundary(unitDirection, segment.MidpointDirection)
            <= BoundaryInfluenceAngularThreshold)
        {
            if (segment.Kinematics == PlateBoundaryKinematics.Divergent)
                ridgeUplift = ocean.RidgeReliefMeters * segment.BoundaryStress;

            if (segment.Kinematics == PlateBoundaryKinematics.Convergent
                && TectonicPlateLayout.IsOnSubductingSide(unitDirection, segment, layout.Plates))
                trenchCarve = ocean.TrenchMaxExtraDepthMeters * segment.BoundaryStress;
        }

        var totalCarve = Math.Clamp(
            zoneCarve + plainContribution + trenchCarve - ridgeUplift,
            0d,
            maxDepth);

        if (flags.EnableOceanNearshoreSandPlain
            && subSeaDepthMeters <= TerrainTuning.NearshoreWaterMaxDepthMeters
            && segment is not null
            && TectonicPlateLayout.AngularDistanceToBoundary(unitDirection, segment.MidpointDirection)
            <= BoundaryInfluenceAngularThreshold)
            totalCarve = Math.Min(totalCarve, Math.Max(subSeaDepthMeters, targetDepth) * 0.35d);

        return totalCarve;
    }

    internal static double EvaluateLegacyNoise(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double subSeaDepthMeters,
        double macroShelfHeightMeters,
        double seaLevelMeters,
        TerrainGenerationFeatureFlags flags)
    {
        if (!flags.EnableOceanAbyssalPlain)
            return 0d;

        var shoreDistanceMeters = ShoreDistanceEvaluator.EvaluateSeawardDistanceMeters(
            planet,
            unitDirection,
            macroShelfHeightMeters,
            seaLevelMeters);
        var targetDepth = OceanZoneDepthEvaluation.ResolveTargetSeabedDepthMeters(planet, shoreDistanceMeters);
        var zoneCarve = Math.Max(0d, targetDepth - subSeaDepthMeters);
        if (zoneCarve <= 0d)
            return 0d;

        var profile = planet.Terrain.Profile;
        var seed = planet.Terrain.Seed;
        var radius = planet.RadiusMeters;
        var warped = TerrainNoiseSampler.Warp(unitDirection, radius, seed, profile);
        var abyssNoise = Normalize01(TerrainNoiseSampler.SampleFractalNoise(
            warped,
            radius,
            profile.OceanBathymetryWavelengthMeters,
            octaves: 3,
            persistence: 0.55,
            lacunarity: 2.0,
            seed + 881));
        return zoneCarve + (abyssNoise * profile.OceanBathymetryAmplitudeMeters * 0.08d);
    }

    internal static double ResolveMacroOceanProgress(
        PlanetDefinition planet,
        double macroShelfHeightMeters,
        double seaLevelMeters)
    {
        var macroSubSea = Math.Max(0d, seaLevelMeters - macroShelfHeightMeters);
        if (macroSubSea <= 0d)
            return 0d;

        var continentalAmplitude = Math.Max(planet.Terrain.Profile.ContinentalAmplitudeMeters, 1d);
        return Math.Clamp(macroSubSea / continentalAmplitude, 0d, 1d);
    }

    private static double SmoothRamp(double value, double start, double end)
    {
        if (end <= start)
            return value >= end ? 1d : 0d;

        var t = (value - start) / (end - start);
        t = Math.Clamp(t, 0d, 1d);
        return t * t * (3d - (2d * t));
    }

    private static double Normalize01(double value) => (value + 1d) * 0.5d;
}
