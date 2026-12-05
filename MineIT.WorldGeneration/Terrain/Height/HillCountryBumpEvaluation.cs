using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Terrain.Height;

internal static class HillCountryBumpEvaluation
{
    private const int BumpNoiseSeedOffset = 847;

    internal static double Evaluate(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        HillCountryFieldSample field) =>
        EvaluateDetail(planet, sampleDirection, field).BumpMeters;

    internal static HillCountryBumpResult EvaluateDetail(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        HillCountryFieldSample field)
    {
        if (!field.IsActive)
            return default;

        var profile = planet.Terrain.Profile;

        var heightScale = Lerp(
            TerrainTuning.HillCountryHeightScaleMin,
            profile.HillCountryHeightEnvelopeMax,
            field.HeightEnvelope01);

        // Province modulates regional intensity above a floor so quiet belts stay quieter while
        // density/height/width/steepness fields keep varying everywhere billow is active.
        var provinceWeight = Lerp(
            TerrainTuning.HillCountryProvinceWeightFloor,
            1d,
            Smoothstep(profile.HillCountryProvinceActiveNormMin, 1d, field.ProvinceNorm));

        // Spacing (density) and width variety via four fixed-frequency samples (bilinear blend). Never sweep
        // wavelength per sample — that aliases into moiré spikes on the sphere.
        var bumpNoise = SampleBilinearBillow(planet, sampleDirection, profile, field);

        // Slope profile remaps bump noise before amplitude: gentle rolling vs cliff-like flanks, decoupled
        // from spacing wavelength and height envelope.
        var shapedBump = ApplySlopeProfile(bumpNoise, field.Steepness01);

        // Keep slopes gentle at narrow widths: only the wider mounds are allowed to reach full height, so a
        // tall hill is always a wide hill. Narrow mounds stay proportionally shorter instead of steep spikes.
        var widthHeightGain = Lerp(
            TerrainTuning.HillCountryNarrowMoundHeightScale,
            1d,
            field.WidthBias01);

        var bumpMeters = shapedBump
            * profile.HillCountryBumpAmplitudeMeters
            * heightScale
            * provinceWeight
            * widthHeightGain;

        return new HillCountryBumpResult(bumpMeters, shapedBump);
    }

    private static double SampleBilinearBillow(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        PlanetTerrainProfile profile,
        HillCountryFieldSample field)
    {
        var spacingT = 1d - field.Density01;
        var widthT = field.WidthBias01;

        var denseNarrow = SampleBillow(
            planet,
            sampleDirection,
            profile.HillCountryBumpSpacingDenseWavelengthMeters);
        var denseWide = SampleBillow(
            planet,
            sampleDirection,
            profile.HillCountryBumpWavelengthMaxMeters);
        var sparseNarrow = SampleBillow(
            planet,
            sampleDirection,
            profile.HillCountryBumpSpacingSparseWavelengthMeters);
        var sparseWide = SampleBillow(
            planet,
            sampleDirection,
            Math.Max(
                profile.HillCountryBumpSpacingSparseWavelengthMeters,
                profile.HillCountryBumpWavelengthMaxMeters));

        var denseRow = Lerp(denseNarrow, denseWide, widthT);
        var sparseRow = Lerp(sparseNarrow, sparseWide, widthT);
        return Lerp(denseRow, sparseRow, spacingT);
    }

    private static double ApplySlopeProfile(double bumpNoise, double steepness01)
    {
        var t = Math.Clamp(bumpNoise, 0d, 1d);
        var steepness = Math.Clamp(steepness01, 0d, 1d);

        var contrastGain = Lerp(1d, TerrainTuning.HillCountrySlopeContrastGainMax, steepness);
        var contrastStretched = Math.Clamp(0.5d + ((t - 0.5d) * contrastGain), 0d, 1d);
        var contrasted = Lerp(t, contrastStretched, steepness);

        var shapingExponent = Lerp(
            TerrainTuning.HillCountryBumpShapingExponentGentle,
            TerrainTuning.HillCountryBumpShapingExponentSteep,
            steepness);

        var edgeFraction = Lerp(
            TerrainTuning.HillCountrySlopeTransitionMin,
            TerrainTuning.HillCountrySlopeTransitionMax,
            steepness);

        var edgeRemapped = RemapWithEdgeFraction(contrasted, edgeFraction);
        return Math.Pow(edgeRemapped, shapingExponent);
    }

    private static double RemapWithEdgeFraction(double t, double edgeFraction)
    {
        var edge = Math.Clamp(edgeFraction, 0.02d, 0.48d);
        if (edge >= TerrainTuning.HillCountrySlopeTransitionMin - 0.01d)
            return t;

        if (t <= edge)
            return Smoothstep(0d, 1d, t / edge) * edge;

        if (t >= 1d - edge)
            return (1d - edge) + (Smoothstep(0d, 1d, (t - (1d - edge)) / edge) * edge);

        return edge + (((t - edge) / Math.Max(1d - (2d * edge), 1e-9)) * (1d - (2d * edge)));
    }

    private static double SampleBillow(
        PlanetDefinition planet,
        Vector3D sampleDirection,
        double wavelengthMeters)
    {
        var raw = TerrainNoiseSampler.SampleBillowGradientNoise(
            sampleDirection,
            planet.RadiusMeters,
            wavelengthMeters,
            octaves: TerrainTuning.HillCountryBumpNoiseOctaves,
            persistence: TerrainTuning.HillCountryBumpNoisePersistence,
            lacunarity: 2.15,
            planet.Terrain.Seed + BumpNoiseSeedOffset,
            creaseSoftness: TerrainTuning.HillCountryBumpCreaseSoftness);

        // Raw billow peaks near ~0.61; rescale to 0..1 so bump amplitude metres match visible hill height.
        return Math.Clamp(raw * TerrainTuning.HillCountryBillowOutputNormalizationGain, 0d, 1d);
    }

    private static double Lerp(double min, double max, double t) =>
        min + ((max - min) * Math.Clamp(t, 0d, 1d));

    private static double Smoothstep(double edge0, double edge1, double value)
    {
        var t = Math.Clamp((value - edge0) / Math.Max(edge1 - edge0, 1e-9), 0d, 1d);
        return t * t * (3d - (2d * t));
    }
}
