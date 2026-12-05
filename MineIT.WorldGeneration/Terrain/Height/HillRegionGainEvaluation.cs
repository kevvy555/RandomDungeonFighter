using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Terrain.Height;

internal static class HillRegionGainEvaluation
{
    private const int RegionNoiseSeedOffset = 821;

    internal static double Evaluate(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        double continentalMeters) =>
        Resolve(planet, sampleDirection, continentalMeters).Gain;

    internal static HillRegionContext Resolve(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        double continentalMeters)
    {
        var flags = planet.ResolvedFeatureFlags;
        if (!flags.EnableHeightHillRegions || !flags.EnableHeightHills)
            return HillRegionContext.Neutral;

        var profile = planet.Terrain.Profile;
        if (continentalMeters < profile.SeaLevelMeters)
            return HillRegionContext.Neutral;

        var regionNoise = TerrainNoiseSampler.SampleFractalGradientNoise(
            sampleDirection,
            planet.RadiusMeters,
            profile.HillRegionWavelengthMeters,
            octaves: TerrainTuning.HillRegionNoiseOctaves,
            persistence: 0.5,
            lacunarity: 2.0,
            planet.Terrain.Seed + RegionNoiseSeedOffset);

        var provinceNorm = Normalize01(regionNoise);
        var gain = Lerp(profile.HillRegionGainMin, profile.HillRegionGainMax, provinceNorm);
        gain = CoastalMarginEvaluation.ResolveLandSideHillGainMultiplier(planet, continentalMeters, gain);
        return new HillRegionContext(gain, provinceNorm, IsOnLand: true);
    }

    private static double Normalize01(double value) =>
        (Math.Clamp(value / TerrainTuning.HillFieldNoiseSpread, -1d, 1d) + 1d) * 0.5d;

    private static double Lerp(double min, double max, double t) =>
        min + ((max - min) * Math.Clamp(t, 0d, 1d));
}
