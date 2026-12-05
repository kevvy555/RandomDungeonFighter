using MineIT.WorldGeneration.Maps.Coastal;
using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Terrain.Height;

/// <summary>
/// Naturalizes continental and basin margin geometry without flattening escarpments.
/// </summary>
internal static class CoastalMarginEvaluation
{
    private const int TalusNoiseSeedOffset = 947;

    internal static double ResolveLandSideHillGainMultiplier(
        PlanetDefinition planet,
        double macroShelfHeightMeters,
        double baseGain)
    {
        if (!planet.ResolvedFeatureFlags.EnableOceanOpenWater)
            return baseGain;

        var seaLevel = planet.Terrain.Profile.SeaLevelMeters;
        if (macroShelfHeightMeters < seaLevel)
            return baseGain;

        var distanceAboveSeaOnMacro = macroShelfHeightMeters - seaLevel;
        var marginBand = ResolveMacroCoastMarginBandMeters(planet);
        if (distanceAboveSeaOnMacro > marginBand)
            return baseGain;

        var t = distanceAboveSeaOnMacro / Math.Max(marginBand, 1e-9);
        var minGain = TerrainTuning.CoastalHillFalloffMinGain;
        return minGain + ((baseGain - minGain) * t);
    }

    internal static double EvaluateTalusCarveMeters(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double macroShelfHeightMeters,
        double heightMeters,
        double seaLevelMeters,
        BasinHeightContributionResult basinContribution)
    {
        if (!planet.ResolvedFeatureFlags.EnableOceanOpenWater
            || !planet.ResolvedFeatureFlags.EnableHeightContinentalMacro
            || basinContribution.InDepression)
            return 0d;

        if (macroShelfHeightMeters < seaLevelMeters)
            return 0d;

        var marginDistance = macroShelfHeightMeters - seaLevelMeters;
        if (marginDistance > ResolveMacroCoastMarginBandMeters(planet))
            return 0d;

        var heightAboveSea = heightMeters - seaLevelMeters;
        if (heightAboveSea <= 2d)
            return 0d;

        var cliffBlend = ResolveTalusCliffBlend(
            planet,
            unitDirection,
            macroShelfHeightMeters,
            heightMeters,
            seaLevelMeters);
        if (cliffBlend <= 0d)
            return 0d;

        var proximity = 1d - (marginDistance / ResolveMacroCoastMarginBandMeters(planet));
        var erosionNoise = SampleTalusNoise(planet, unitDirection);
        var faceFraction = Math.Clamp((heightAboveSea - 2d) / Math.Max(heightAboveSea, 1d), 0d, 1d);
        return erosionNoise * TerrainTuning.CoastalTalusMaxCarveMeters * proximity * proximity * faceFraction * cliffBlend;
    }

    internal static double EvaluateBeachRampCarveMeters(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double macroShelfHeightMeters,
        double heightMeters,
        double seaLevelMeters,
        BasinHeightContributionResult basinContribution)
    {
        if (!planet.ResolvedFeatureFlags.EnableOceanOpenWater
            || !planet.ResolvedFeatureFlags.EnableHeightContinentalMacro
            || basinContribution.InDepression)
            return 0d;

        if (macroShelfHeightMeters < seaLevelMeters)
            return 0d;

        // Gate and falloff must use horizontal shore distance — not macro height-above-sea.
        // Comparing height (tens of m) to a km-scale backshore band made proximity ≈ 1 on almost
        // all land and flattened inland hills while hydrology (which skips this carve) kept high lakes.
        var backshoreMaxMeters = CoastalBandDistanceThresholds.ScaleKilometers(
            CoastalBandDistanceThresholds.BackshoreMaxKilometers,
            planet.RadiusMeters) * 1_000d;
        var inlandDistance = ShoreDistanceEvaluator.EvaluateLandwardDistanceMeters(
            planet,
            unitDirection,
            macroShelfHeightMeters,
            seaLevelMeters);
        if (inlandDistance >= backshoreMaxMeters)
            return 0d;

        var beachBlend = ResolveBeachGentleBlend(planet, unitDirection);
        if (beachBlend <= 0d)
            return 0d;

        var intertidalMaxMeters = CoastalBandDistanceThresholds.ScaleKilometers(
            CoastalBandDistanceThresholds.IntertidalMaxKilometers,
            planet.RadiusMeters) * 1_000d;
        var targetElevation = ResolveBeachTargetElevationMeters(
            seaLevelMeters,
            inlandDistance,
            intertidalMaxMeters);
        if (heightMeters <= targetElevation)
            return 0d;

        var proximity = 1d - SmoothRamp(inlandDistance, 0d, backshoreMaxMeters);
        return (heightMeters - targetElevation)
            * beachBlend
            * proximity
            * TerrainTuning.CoastalBeachRampStrength;
    }

    private static double ResolveBeachTargetElevationMeters(
        double seaLevelMeters,
        double inlandDistanceMeters,
        double intertidalMaxMeters)
    {
        var t = SmoothRamp(inlandDistanceMeters, 0d, Math.Max(intertidalMaxMeters, 1d));
        return seaLevelMeters + (TerrainTuning.IntertidalMaxElevationMeters * t);
    }

    private static double ResolveTalusCliffBlend(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double macroShelfHeightMeters,
        double heightMeters,
        double seaLevelMeters)
    {
        var placementSlope = TerrainMacroShelfEvaluation.EvaluateMacroShelfGradient(planet, unitDirection);
        var heightAboveSea = Math.Max(0d, heightMeters - seaLevelMeters);
        var inlandDistance = ShoreDistanceEvaluator.EvaluateLandwardDistanceMeters(
            planet,
            unitDirection,
            macroShelfHeightMeters,
            seaLevelMeters);
        var reliefBand = Math.Min(
            inlandDistance,
            ResolveMacroCoastMarginBandMeters(planet));
        var reliefSlope = heightAboveSea / Math.Max(reliefBand, 50d);
        var landSlope = Math.Max(placementSlope, reliefSlope);
        return SmoothRamp(
            landSlope,
            TerrainTuning.CoastalBeachMaxSlope,
            TerrainTuning.CoastalCliffMinSlope);
    }

    private static double ResolveBeachGentleBlend(PlanetDefinition planet, Vector3D unitDirection)
    {
        var placementSlope = TerrainMacroShelfEvaluation.EvaluateMacroShelfGradient(planet, unitDirection);
        return 1d - SmoothRamp(
            placementSlope,
            TerrainTuning.CoastalBeachMaxSlope,
            TerrainTuning.CoastalCliffMinSlope);
    }

    private static double ResolveMacroCoastMarginBandMeters(PlanetDefinition planet)
    {
        var continentalAmplitude = Math.Max(planet.Terrain.Profile.ContinentalAmplitudeMeters, 1d);
        var shelfWidth = Math.Max(planet.Terrain.Profile.Ocean.ContinentalShelfWidthMeters, 1d);
        return Math.Clamp(
            continentalAmplitude * 0.45d,
            80d,
            Math.Min(TerrainTuning.CoastalErosionBandMeters, shelfWidth * 0.04d));
    }

    private static double SampleTalusNoise(PlanetDefinition planet, Vector3D unitDirection)
    {
        var profile = planet.Terrain.Profile;
        var seed = planet.Terrain.Seed + TalusNoiseSeedOffset;
        var radius = planet.RadiusMeters;
        var sampleDirection = planet.ResolvedFeatureFlags.EnableHeightDomainWarp
            ? TerrainNoiseSampler.Warp(unitDirection, radius, planet.Terrain.Seed, profile)
            : unitDirection;

        var noise = TerrainNoiseSampler.SampleFractalNoise(
            sampleDirection,
            radius,
            profile.Ocean.NearshoreSandPlainWidthMeters,
            octaves: 3,
            persistence: 0.55,
            lacunarity: 2.0,
            seed);

        return Math.Clamp((noise + 1d) * 0.5d, 0d, 1d);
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
