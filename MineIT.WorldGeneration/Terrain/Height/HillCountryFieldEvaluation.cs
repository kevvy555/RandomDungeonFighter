using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Terrain.Height;

internal static class HillCountryFieldEvaluation
{
    private const int DensityNoiseSeedOffset = 829;
    private const int HeightEnvelopeNoiseSeedOffset = 833;
    private const int WidthBiasNoiseSeedOffset = 839;
    private const int SlopeNoiseSeedOffset = 841;
    private const int MicroRoughnessNoiseSeedOffset = 845;
    private const int ChunkDensityNoiseSeedOffset = 861;
    private const int ChunkStrengthNoiseSeedOffset = 863;
    private const int ChunkSizeNoiseSeedOffset = 867;

    internal static HillCountryFieldSample Evaluate(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        HillRegionContext hillRegion)
    {
        var flags = planet.ResolvedFeatureFlags;
        if (!flags.EnableHeightHillRegions
            || !flags.EnableHeightHills
            || !hillRegion.IsOnLand
            || hillRegion.ProvinceNorm < planet.Terrain.Profile.HillCountryProvinceActiveNormMin)
        {
            return new HillCountryFieldSample(
                0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, hillRegion.ProvinceNorm, IsActive: false);
        }

        var profile = planet.Terrain.Profile;
        var radius = planet.RadiusMeters;
        var seed = planet.Terrain.Seed;

        var density01 = SampleField01(
            sampleDirection, radius, profile.HillCountryDensityWavelengthMeters, seed + DensityNoiseSeedOffset);
        var heightEnvelope01 = SampleField01(
            sampleDirection, radius, profile.HillCountryHeightEnvelopeWavelengthMeters, seed + HeightEnvelopeNoiseSeedOffset);
        var widthBias01 = SampleField01(
            sampleDirection, radius, profile.HillCountryWidthBiasWavelengthMeters, seed + WidthBiasNoiseSeedOffset);
        var steepness01 = SampleField01(
            sampleDirection, radius, profile.HillCountrySlopeWavelengthMeters, seed + SlopeNoiseSeedOffset);
        var microRoughness01 = SampleField01(
            sampleDirection, radius, profile.HillCountryMicroRoughnessWavelengthMeters, seed + MicroRoughnessNoiseSeedOffset);
        var chunkDensity01 = SampleField01(
            sampleDirection, radius, profile.HillCountryChunkDensityWavelengthMeters, seed + ChunkDensityNoiseSeedOffset);
        var chunkStrength01 = SampleField01(
            sampleDirection, radius, profile.HillCountryChunkStrengthWavelengthMeters, seed + ChunkStrengthNoiseSeedOffset);
        var chunkSize01 = SampleField01(
            sampleDirection, radius, profile.HillCountryChunkSizeWavelengthMeters, seed + ChunkSizeNoiseSeedOffset);

        return new HillCountryFieldSample(
            density01,
            heightEnvelope01,
            widthBias01,
            steepness01,
            microRoughness01,
            chunkDensity01,
            chunkStrength01,
            chunkSize01,
            hillRegion.ProvinceNorm,
            IsActive: true);
    }

    private static double SampleField01(
        Vector3D sampleDirection,
        double radius,
        double wavelengthMeters,
        int seed) =>
        Normalize01(TerrainNoiseSampler.SampleFractalGradientNoise(
            sampleDirection,
            radius,
            wavelengthMeters,
            octaves: 2,
            persistence: 0.45,
            lacunarity: 2.0,
            seed));

    private static double Normalize01(double value) =>
        (Math.Clamp(value / TerrainTuning.HillFieldNoiseSpread, -1d, 1d) + 1d) * 0.5d;
}
