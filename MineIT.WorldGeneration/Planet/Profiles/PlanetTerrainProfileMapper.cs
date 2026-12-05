namespace MineIT.WorldGeneration.Planet.Profiles;

using MineIT.WorldGeneration.Planet.Derived;

public static class PlanetTerrainProfileMapper
{
    private const double WaterbodyPlacementFrequencyMin = 0.25d;
    private const double WaterbodyPlacementFrequencyMax = 0.72d;
    private const double WaterbodyPlacementHydrologyBoostMax = 0.18d;
    private const double WaterbodyPlacementFrequencyCap = 0.85d;

    public static PlanetTerrainProfile Map(ElevationGenerationProfile elevation) =>
        Map(elevation, moisture: null);

    public static PlanetTerrainProfile Map(PlanetGenerationProfile generationProfile, float gravityG, float tectonicActivity) =>
        Map(
            generationProfile.Elevation,
            generationProfile.Moisture,
            generationProfile.Geology.Volcanism,
            gravityG,
            tectonicActivity,
            generationProfile);

    public static PlanetTerrainProfile Map(
        ElevationGenerationProfile elevation,
        MoistureGenerationProfile? moisture,
        float volcanism = 0.45f,
        float gravityG = 1f,
        float tectonicActivity = 0.5f,
        PlanetGenerationProfile? generationProfile = null)
    {
        ArgumentNullException.ThrowIfNull(elevation);

        var baseline = PlanetTerrainProfile.DefaultGameplay;
        var seaLevelMeters = TerrainTuning.SeaLevelMeters;
        var continentalScale = Lerp(0.6f, 1.4f, elevation.BaseHeightBias);
        var continentalVariationScale = Lerp(0.5f, 1.5f, elevation.ContinentalHeightVariation);
        var roughnessScale = Lerp(0.5f, 1.8f, elevation.TerrainRoughness);
        var basinStrengthScale = Lerp(0.4f, 1.5f, elevation.BasinStrength);
        var basinFillScale = ComputeBasinFillScale(moisture);
        var basinDepthScale = basinStrengthScale * Lerp(0.6f, 1.4f, basinFillScale);
        var moistureLevel = moisture?.MoistureLevel ?? moisture?.WaterPresence ?? 0f;

        var waterbodyPlacementFrequency = LerpDouble(
            WaterbodyPlacementFrequencyMin,
            WaterbodyPlacementFrequencyMax,
            elevation.BasinStrength);
        if (moisture is not null)
        {
            waterbodyPlacementFrequency += LerpDouble(0d, WaterbodyPlacementHydrologyBoostMax, moistureLevel);
            waterbodyPlacementFrequency = Math.Min(WaterbodyPlacementFrequencyCap, waterbodyPlacementFrequency);
        }

        var waterbodyFeatureRegionSizeMeters = moisture is not null
            ? LerpDouble(
                TerrainTuning.WaterbodyFeatureRegionSizeMeters,
                TerrainTuning.WetWaterbodyFeatureRegionSizeMeters,
                moistureLevel)
            : baseline.WaterbodyFeatureRegionSizeMeters;

        var smallWaterbodyFraction = moisture is not null
            ? Math.Clamp(
                LerpDouble(0.10d, 0.55d, moistureLevel)
                    * LerpDouble(0.8d, 1.2d, 1f - elevation.BasinStrength),
                0.05d,
                0.70d)
            : TerrainTuning.SmallWaterbodyFraction;

        var lakeMinMajorRadiusMeters = LerpDouble(400d, 800d, elevation.BasinStrength);
        var lakeMajorRadiusMaxMeters = LerpDouble(1_200d, 3_200d, elevation.BasinStrength)
            * LerpDouble(0.85d, 1.15d, moistureLevel);
        var pondMaxMajorRadiusMeters = LerpDouble(80d, 160d, moistureLevel);
        var coldThermalFactor = moisture is { IcePotential: > 0.5f }
            ? Math.Clamp(moisture.IcePotential, 0f, 1f)
            : 0f;
        var highlandWaterbodyWeight = Math.Clamp(
            LerpDouble(0.05d, 0.30d, elevation.MountainStrength) * LerpDouble(0.5d, 1.5d, coldThermalFactor),
            0d,
            0.40d);

        var ocean = generationProfile is not null
            ? OceanBathymetryProfileMapper.Map(generationProfile, gravityG, tectonicActivity)
            : OceanBathymetryProfile.DefaultGameplay;

        var landmassCoherence = elevation.LandmassCoherence;
        var continentalWavelengthScale = LandmassCoherenceMapping.ComputeContinentalWavelengthScale(landmassCoherence);
        var domainWarpDistanceScale = LandmassCoherenceMapping.ComputeDomainWarpDistanceScale(landmassCoherence);

        return baseline with
        {
            SeaLevelMeters = seaLevelMeters,
            ContinentalAmplitudeMeters = TerrainTuning.ContinentalAmplitudeMeters * continentalScale * continentalVariationScale,
            ContinentalWavelengthMeters = TerrainTuning.ContinentalWavelengthMeters * continentalWavelengthScale,
            ContinentalShelfOctaves = LandmassCoherenceMapping.ComputeContinentalShelfOctaves(landmassCoherence),
            ContinentalShelfPersistence = LandmassCoherenceMapping.ComputeContinentalShelfPersistence(landmassCoherence),
            DomainWarpDistanceMeters = TerrainTuning.DomainWarpDistanceMeters * domainWarpDistanceScale,
            DomainWarpWavelengthMeters = TerrainTuning.DomainWarpWavelengthMeters * continentalWavelengthScale,
            MountainAmplitudeMeters = LerpDouble(
                TerrainTuning.MountainAmplitudeMinMeters,
                TerrainTuning.MountainAmplitudeMaxMeters,
                elevation.MountainStrength),
            MountainRangeFrequency = LerpDouble(0.22d, 0.55d, elevation.MountainStrength),
            MountainFeatureRegionSizeMeters = LerpDouble(22_000d, 10_000d, elevation.MountainStrength),
            MountainSharpness = LerpDouble(2.0d, 2.9d, volcanism),
            SurfaceRoughnessAmplitudeMeters = TerrainTuning.SurfaceRoughnessAmplitudeMeters * roughnessScale,
            BasinDepthMeters = TerrainTuning.BasinDepthMeters * basinDepthScale,
            WaterbodyPlacementFrequency = waterbodyPlacementFrequency,
            WaterbodyFeatureRegionSizeMeters = waterbodyFeatureRegionSizeMeters,
            SmallWaterbodyFraction = smallWaterbodyFraction,
            PondMaxMajorRadiusMeters = pondMaxMajorRadiusMeters,
            LakeMinMajorRadiusMeters = lakeMinMajorRadiusMeters,
            LakeMajorRadiusMaxMeters = lakeMajorRadiusMaxMeters,
            HighlandWaterbodyWeight = highlandWaterbodyWeight,
            HillAmplitudeMeters = LerpDouble(
                TerrainTuning.HillAmplitudeMinMeters,
                TerrainTuning.HillAmplitudeMaxMeters,
                elevation.BaseHeightBias),
            HillWavelengthMeters = LerpDouble(
                TerrainTuning.HillWavelengthMinMeters,
                TerrainTuning.HillWavelengthMaxMeters,
                elevation.BaseHeightBias),
            RollingHillAmplitudeMeters = LerpDouble(
                TerrainTuning.RollingHillAmplitudeMinMeters,
                TerrainTuning.RollingHillAmplitudeMaxMeters,
                elevation.TerrainRoughness),
            RollingHillWavelengthMeters = LerpDouble(
                TerrainTuning.RollingHillWavelengthMinMeters,
                TerrainTuning.RollingHillWavelengthMaxMeters,
                elevation.TerrainRoughness),
            LocalHillAmplitudeMeters = LerpDouble(
                TerrainTuning.LocalHillAmplitudeMinMeters,
                TerrainTuning.LocalHillAmplitudeMaxMeters,
                elevation.TerrainRoughness),
            LocalHillWavelengthMeters = LerpDouble(
                TerrainTuning.LocalHillWavelengthMinMeters,
                TerrainTuning.LocalHillWavelengthMaxMeters,
                elevation.TerrainRoughness),
            HillRegionGainMax = LerpDouble(
                TerrainTuning.HillRegionGainMinFloor,
                TerrainTuning.HillRegionGainMaxCeiling,
                elevation.TerrainRoughness),
            HillCountryBumpAmplitudeMeters = LerpDouble(
                TerrainTuning.HillCountryBumpAmplitudeMinMeters,
                TerrainTuning.HillCountryBumpAmplitudeMaxMeters,
                elevation.TerrainRoughness),
            HillCountryHeightEnvelopeMax = LerpDouble(
                TerrainTuning.HillCountryHeightEnvelopeMaxMin,
                TerrainTuning.HillCountryHeightEnvelopeMax,
                elevation.TerrainRoughness),
            HillCountryMicroAmplitudeMaxMeters = TerrainTuning.HillCountryMicroAmplitudeMaxMeters,
            HillCountryChunkAmplitudeMaxMeters = TerrainTuning.HillCountryChunkAmplitudeMaxMeters,
            OceanBathymetryAmplitudeMeters = ocean.OceanMaxRockyDepthMeters,
            OceanBathymetryWavelengthMeters = ocean.AbyssalNoiseWavelengthMeters,
            Ocean = ocean,
        };
    }

    internal static float ComputeBasinFillScale(MoistureGenerationProfile? moisture)
    {
        if (moisture is not null)
            return Math.Clamp(moisture.BasinFillScale, 0f, 1f);

        return HydrologyDerivedPropertiesCalculator.ToRuntimeScalar(
            HydrologyDerivedPropertiesCalculator.ComputeBasinFillScale(0f));
    }

    private static float Lerp(float min, float max, float t) =>
        min + ((max - min) * Math.Clamp(t, 0f, 1f));

    private static double LerpDouble(double min, double max, float t) =>
        min + ((max - min) * Math.Clamp(t, 0f, 1f));
}
