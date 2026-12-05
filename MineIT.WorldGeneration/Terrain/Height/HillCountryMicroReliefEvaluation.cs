using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Terrain.Height;

internal static class HillCountryMicroReliefEvaluation
{
    private const int MicroSmoothSeedOffset = 853;
    private const int MicroCraggySeedOffset = 857;
    private const int ChunkWorleySeedOffset = 871;
    private const int ChunkCellGainSeedOffset = 877;

    internal static double Evaluate(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        HillCountryFieldSample field,
        HillCountryBumpResult bump)
    {
        if (!field.IsActive || bump.ShapedBump01 <= 0d)
            return 0d;

        var hillMask = ComputeHillSurfaceMask(bump.ShapedBump01);
        if (hillMask <= 0d)
            return 0d;

        var profile = planet.Terrain.Profile;
        var provinceWeight = ComputeProvinceWeight(profile, field.ProvinceNorm);
        var mask = hillMask * provinceWeight;

        var fineMeters = EvaluateFineMicro(planet, sampleDirection, field, profile, mask);
        var chunkMeters = EvaluateChunkMicro(planet, sampleDirection, field, profile, mask);

        return fineMeters + chunkMeters;
    }

    private static double EvaluateFineMicro(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        HillCountryFieldSample field,
        PlanetTerrainProfile profile,
        double mask)
    {
        var radius = planet.RadiusMeters;
        var seed = planet.Terrain.Seed;
        var roughness = Math.Clamp(field.MicroRoughness01, 0d, 1d);

        var smooth = SampleSmoothMicro(sampleDirection, profile, radius, seed);
        var craggy = SampleCraggyMicro(sampleDirection, profile, radius, seed);
        var micro01 = Lerp(smooth, craggy, roughness);

        var amplitude = Lerp(
            TerrainTuning.HillCountryMicroAmplitudeSmoothMeters,
            profile.HillCountryMicroAmplitudeMaxMeters,
            roughness);

        return micro01 * amplitude * mask * TerrainTuning.HillCountryMicroFineStrength;
    }

    private static double EvaluateChunkMicro(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        HillCountryFieldSample field,
        PlanetTerrainProfile profile,
        double mask)
    {
        var radius = planet.RadiusMeters;
        var seed = planet.Terrain.Seed;
        var chunkStrength = Math.Clamp(field.ChunkStrength01, 0d, 1d);
        var chunkSize = Math.Clamp(field.ChunkSize01, 0d, 1d);
        var densityScale = ComputeChunkDensityScale(field.ChunkDensity01);

        var worley = SampleBilinearWorley(sampleDirection, profile, radius, seed, chunkSize);
        var bulge01 = Smoothstep(
            TerrainTuning.HillCountryChunkBulgeEdgeMin,
            TerrainTuning.HillCountryChunkBulgeEdgeMax,
            worley.Value01);

        if (bulge01 <= 0d)
            return 0d;

        var amplitude = Lerp(
            TerrainTuning.HillCountryChunkAmplitudeMinMeters,
            profile.HillCountryChunkAmplitudeMaxMeters,
            chunkStrength);

        return bulge01 * worley.CellGain01 * amplitude * densityScale * mask;
    }

    private static double ComputeChunkDensityScale(double chunkDensity01)
    {
        return Smoothstep(
            TerrainTuning.HillCountryChunkDensityThreshold,
            1d,
            Math.Clamp(chunkDensity01, 0d, 1d));
    }

    private static WorleyCellSample SampleBilinearWorley(
        Vector3D sampleDirection,
        PlanetTerrainProfile profile,
        double radius,
        int seed,
        double chunkSize01)
    {
        var small = SampleWorley(
            sampleDirection,
            radius,
            profile.HillCountryChunkCellSpacingSmallMeters,
            seed);
        var large = SampleWorley(
            sampleDirection,
            radius,
            profile.HillCountryChunkCellSpacingLargeMeters,
            seed);

        return new WorleyCellSample(
            Lerp(small.Value01, large.Value01, chunkSize01),
            Lerp(small.CellGain01, large.CellGain01, chunkSize01));
    }

    private static WorleyCellSample SampleWorley(
        Vector3D sampleDirection,
        double radius,
        double cellSpacingMeters,
        int seed) =>
        TerrainNoiseSampler.SampleWorleyF2MinusF1(
            sampleDirection,
            radius,
            cellSpacingMeters,
            seed + ChunkWorleySeedOffset,
            ChunkCellGainSeedOffset,
            TerrainTuning.HillCountryChunkWorleyNormalizer,
            TerrainTuning.HillCountryChunkCellGainMin,
            TerrainTuning.HillCountryChunkCellGainMax);

    private static double ComputeHillSurfaceMask(double shapedBump01)
    {
        return Smoothstep(
            TerrainTuning.HillCountryMicroMaskBumpStart,
            1d,
            Math.Clamp(shapedBump01, 0d, 1d));
    }

    private static double ComputeProvinceWeight(PlanetTerrainProfile profile, double provinceNorm)
    {
        return Lerp(
            TerrainTuning.HillCountryProvinceWeightFloor,
            1d,
            Smoothstep(profile.HillCountryProvinceActiveNormMin, 1d, provinceNorm));
    }

    private static double SampleSmoothMicro(
        Vector3D sampleDirection,
        PlanetTerrainProfile profile,
        double radius,
        int seed)
    {
        var raw = TerrainNoiseSampler.SampleFractalGradientNoise(
            sampleDirection,
            radius,
            profile.HillCountryMicroWavelengthSmoothMeters,
            octaves: TerrainTuning.HillCountryMicroSmoothNoiseOctaves,
            persistence: TerrainTuning.HillCountryMicroSmoothNoisePersistence,
            lacunarity: 2.2,
            seed + MicroSmoothSeedOffset);

        return Math.Clamp(Math.Abs(raw) / TerrainTuning.HillFieldNoiseSpread, 0d, 1d);
    }

    private static double SampleCraggyMicro(
        Vector3D sampleDirection,
        PlanetTerrainProfile profile,
        double radius,
        int seed)
    {
        return Math.Clamp(
            TerrainNoiseSampler.SampleRidgedNoise(
                sampleDirection,
                radius,
                profile.HillCountryMicroWavelengthCraggyMeters,
                octaves: TerrainTuning.HillCountryMicroCraggyNoiseOctaves,
                persistence: TerrainTuning.HillCountryMicroCraggyNoisePersistence,
                lacunarity: 2.25,
                seed + MicroCraggySeedOffset),
            0d,
            1d);
    }

    private static double Lerp(double min, double max, double t) =>
        min + ((max - min) * Math.Clamp(t, 0d, 1d));

    private static double Smoothstep(double edge0, double edge1, double value)
    {
        var t = Math.Clamp((value - edge0) / Math.Max(edge1 - edge0, 1e-9), 0d, 1d);
        return t * t * (3d - (2d * t));
    }
}
