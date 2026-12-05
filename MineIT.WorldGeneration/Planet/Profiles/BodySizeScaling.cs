namespace MineIT.WorldGeneration.Planet.Profiles;

/// <summary>
/// Stage 1.4b body-size scaling for rocky planets. See BodySizeScaling.md.
/// </summary>
public static class BodySizeScaling
{
    public const double RockyPlanetRadiusMinKm = 500d;
    public const double RockyPlanetRadiusMaxKm = 12_000d;
    public const double RockyPlanetReferenceRadiusKm = 6_250d;
    private const double MacroScaleMin = 0.55d;
    private const double MacroScaleMax = 1.45d;

    public static double ComputeRockyPlanetMacroScale(double radiusKm)
    {
        var sizeNorm = Math.Clamp(
            (radiusKm - RockyPlanetRadiusMinKm) / (RockyPlanetRadiusMaxKm - RockyPlanetRadiusMinKm),
            0d,
            1d);

        return MacroScaleMin + ((MacroScaleMax - MacroScaleMin) * sizeNorm);
    }

    public static PlanetTerrainProfile ApplyRockyPlanet(PlanetTerrainProfile profile, double radiusKm)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var macroScale = ComputeRockyPlanetMacroScale(radiusKm);
        var scaledOcean = profile.Ocean with
        {
            ContinentalShelfWidthMeters = profile.Ocean.ContinentalShelfWidthMeters * macroScale,
            AbyssalNoiseWavelengthMeters = profile.Ocean.AbyssalNoiseWavelengthMeters * macroScale,
            NearshoreSandPlainWidthMeters = profile.Ocean.NearshoreSandPlainWidthMeters * macroScale,
        };

        return profile with
        {
            ContinentalWavelengthMeters = profile.ContinentalWavelengthMeters * macroScale,
            HillWavelengthMeters = profile.HillWavelengthMeters * macroScale,
            RollingHillWavelengthMeters = profile.RollingHillWavelengthMeters * macroScale,
            LocalHillWavelengthMeters = profile.LocalHillWavelengthMeters * macroScale,
            MountainMaskWavelengthMeters = profile.MountainMaskWavelengthMeters * macroScale,
            MountainRidgeWavelengthMeters = profile.MountainRidgeWavelengthMeters * macroScale,
            BasinWavelengthMeters = profile.BasinWavelengthMeters * macroScale,
            HillRegionWavelengthMeters = profile.HillRegionWavelengthMeters * macroScale,
            HillCountryDensityWavelengthMeters = profile.HillCountryDensityWavelengthMeters * macroScale,
            HillCountryHeightEnvelopeWavelengthMeters = profile.HillCountryHeightEnvelopeWavelengthMeters * macroScale,
            HillCountryWidthBiasWavelengthMeters = profile.HillCountryWidthBiasWavelengthMeters * macroScale,
            HillCountrySlopeWavelengthMeters = profile.HillCountrySlopeWavelengthMeters * macroScale,
            HillCountryBumpSpacingDenseWavelengthMeters = profile.HillCountryBumpSpacingDenseWavelengthMeters * macroScale,
            HillCountryBumpSpacingSparseWavelengthMeters = profile.HillCountryBumpSpacingSparseWavelengthMeters * macroScale,
            HillCountryBumpWavelengthMinMeters = profile.HillCountryBumpWavelengthMinMeters * macroScale,
            HillCountryBumpWavelengthMaxMeters = profile.HillCountryBumpWavelengthMaxMeters * macroScale,
            HillCountryMicroRoughnessWavelengthMeters = profile.HillCountryMicroRoughnessWavelengthMeters * macroScale,
            HillCountryMicroWavelengthSmoothMeters = profile.HillCountryMicroWavelengthSmoothMeters * macroScale,
            HillCountryMicroWavelengthCraggyMeters = profile.HillCountryMicroWavelengthCraggyMeters * macroScale,
            HillCountryChunkDensityWavelengthMeters = profile.HillCountryChunkDensityWavelengthMeters * macroScale,
            HillCountryChunkStrengthWavelengthMeters = profile.HillCountryChunkStrengthWavelengthMeters * macroScale,
            HillCountryChunkSizeWavelengthMeters = profile.HillCountryChunkSizeWavelengthMeters * macroScale,
            HillCountryChunkCellSpacingSmallMeters = profile.HillCountryChunkCellSpacingSmallMeters * macroScale,
            HillCountryChunkCellSpacingLargeMeters = profile.HillCountryChunkCellSpacingLargeMeters * macroScale,
            OceanBathymetryWavelengthMeters = scaledOcean.AbyssalNoiseWavelengthMeters,
            DomainWarpWavelengthMeters = profile.DomainWarpWavelengthMeters * macroScale,
            DomainWarpDistanceMeters = profile.DomainWarpDistanceMeters * macroScale,
            MountainFeatureRegionSizeMeters = profile.MountainFeatureRegionSizeMeters * macroScale,
            WaterbodyFeatureRegionSizeMeters = profile.WaterbodyFeatureRegionSizeMeters * macroScale,
            Ocean = scaledOcean,
        };
    }
}
