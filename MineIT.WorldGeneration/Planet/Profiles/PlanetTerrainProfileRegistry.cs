namespace MineIT.WorldGeneration.Planet.Profiles;

public static class PlanetTerrainProfileIds
{
    public const string DefaultGameplay = "default-gameplay";
    public const string DemoAmplitude = "demo-amplitude";
    public const string FlatTest = "flat-test";
}

public static class PlanetTerrainProfileRegistry
{
    public static string GetProfileId(PlanetTerrainProfile profile)
    {
        if (Matches(profile, PlanetTerrainProfile.DefaultGameplay))
            return PlanetTerrainProfileIds.DefaultGameplay;

        if (Matches(profile, PlanetTerrainProfile.DefaultGameplay.WithDemoAmplitudeOverrides()))
            return PlanetTerrainProfileIds.DemoAmplitude;

        if (Matches(profile, PlanetTerrainProfile.DefaultGameplay.WithFlatTestOverrides()))
            return PlanetTerrainProfileIds.FlatTest;

        return $"{PlanetTerrainProfileIds.DefaultGameplay}:{ComputeHash(profile):X8}";
    }

    public static PlanetTerrainProfile ResolveProfile(string profileId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);

        return profileId switch
        {
            PlanetTerrainProfileIds.DefaultGameplay => PlanetTerrainProfile.DefaultGameplay,
            PlanetTerrainProfileIds.DemoAmplitude => PlanetTerrainProfile.DefaultGameplay.WithDemoAmplitudeOverrides(),
            PlanetTerrainProfileIds.FlatTest => PlanetTerrainProfile.DefaultGameplay.WithFlatTestOverrides(),
            _ => PlanetTerrainProfile.DefaultGameplay,
        };
    }

    public static bool IsKnownProfileId(string profileId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);

        return profileId is PlanetTerrainProfileIds.DefaultGameplay
            or PlanetTerrainProfileIds.DemoAmplitude
            or PlanetTerrainProfileIds.FlatTest;
    }

    private static bool Matches(PlanetTerrainProfile left, PlanetTerrainProfile right) =>
        ProfilesEqual(left, right);

    private static bool ProfilesEqual(PlanetTerrainProfile left, PlanetTerrainProfile right) =>
        left.SeaLevelMeters == right.SeaLevelMeters
        && left.ContinentalAmplitudeMeters == right.ContinentalAmplitudeMeters
        && left.ContinentalWavelengthMeters == right.ContinentalWavelengthMeters
        && left.MountainAmplitudeMeters == right.MountainAmplitudeMeters
        && left.MountainMaskWavelengthMeters == right.MountainMaskWavelengthMeters
        && left.MountainRidgeWavelengthMeters == right.MountainRidgeWavelengthMeters
        && left.MountainSharpness == right.MountainSharpness
        && left.HillAmplitudeMeters == right.HillAmplitudeMeters
        && left.HillWavelengthMeters == right.HillWavelengthMeters
        && left.RollingHillAmplitudeMeters == right.RollingHillAmplitudeMeters
        && left.RollingHillWavelengthMeters == right.RollingHillWavelengthMeters
        && left.LocalHillAmplitudeMeters == right.LocalHillAmplitudeMeters
        && left.LocalHillWavelengthMeters == right.LocalHillWavelengthMeters
        && left.HillRegionWavelengthMeters == right.HillRegionWavelengthMeters
        && left.HillRegionGainMin == right.HillRegionGainMin
        && left.HillRegionGainMax == right.HillRegionGainMax
        && left.HillCountryProvinceActiveNormMin == right.HillCountryProvinceActiveNormMin
        && left.HillCountryDensityWavelengthMeters == right.HillCountryDensityWavelengthMeters
        && left.HillCountryHeightEnvelopeWavelengthMeters == right.HillCountryHeightEnvelopeWavelengthMeters
        && left.HillCountryWidthBiasWavelengthMeters == right.HillCountryWidthBiasWavelengthMeters
        && left.HillCountrySlopeWavelengthMeters == right.HillCountrySlopeWavelengthMeters
        && left.HillCountryBumpSpacingDenseWavelengthMeters == right.HillCountryBumpSpacingDenseWavelengthMeters
        && left.HillCountryBumpSpacingSparseWavelengthMeters == right.HillCountryBumpSpacingSparseWavelengthMeters
        && left.HillCountryBumpWavelengthMinMeters == right.HillCountryBumpWavelengthMinMeters
        && left.HillCountryBumpWavelengthMaxMeters == right.HillCountryBumpWavelengthMaxMeters
        && left.HillCountryBumpAmplitudeMeters == right.HillCountryBumpAmplitudeMeters
        && left.HillCountryHeightEnvelopeMax == right.HillCountryHeightEnvelopeMax
        && left.HillCountryMicroRoughnessWavelengthMeters == right.HillCountryMicroRoughnessWavelengthMeters
        && left.HillCountryMicroWavelengthSmoothMeters == right.HillCountryMicroWavelengthSmoothMeters
        && left.HillCountryMicroWavelengthCraggyMeters == right.HillCountryMicroWavelengthCraggyMeters
        && left.HillCountryMicroAmplitudeMaxMeters == right.HillCountryMicroAmplitudeMaxMeters
        && left.HillCountryChunkDensityWavelengthMeters == right.HillCountryChunkDensityWavelengthMeters
        && left.HillCountryChunkStrengthWavelengthMeters == right.HillCountryChunkStrengthWavelengthMeters
        && left.HillCountryChunkSizeWavelengthMeters == right.HillCountryChunkSizeWavelengthMeters
        && left.HillCountryChunkCellSpacingSmallMeters == right.HillCountryChunkCellSpacingSmallMeters
        && left.HillCountryChunkCellSpacingLargeMeters == right.HillCountryChunkCellSpacingLargeMeters
        && left.HillCountryChunkAmplitudeMaxMeters == right.HillCountryChunkAmplitudeMaxMeters
        && left.HillCountryBroadHillAttenuation == right.HillCountryBroadHillAttenuation
        && left.SurfaceRoughnessAmplitudeMeters == right.SurfaceRoughnessAmplitudeMeters
        && left.SurfaceRoughnessWavelengthMeters == right.SurfaceRoughnessWavelengthMeters
        && left.BasinDepthMeters == right.BasinDepthMeters
        && left.BasinWavelengthMeters == right.BasinWavelengthMeters
        && left.DomainWarpDistanceMeters == right.DomainWarpDistanceMeters
        && left.DomainWarpWavelengthMeters == right.DomainWarpWavelengthMeters
        && left.NormalSampleSpacingMeters == right.NormalSampleSpacingMeters
        && left.WaterbodyPlacementFrequency == right.WaterbodyPlacementFrequency
        && left.MountainRangeFrequency == right.MountainRangeFrequency
        && left.MountainFeatureRegionSizeMeters == right.MountainFeatureRegionSizeMeters
        && left.WaterbodyFeatureRegionSizeMeters == right.WaterbodyFeatureRegionSizeMeters
        && left.SmallWaterbodyFraction == right.SmallWaterbodyFraction
        && left.PondMaxMajorRadiusMeters == right.PondMaxMajorRadiusMeters
        && left.LakeMinMajorRadiusMeters == right.LakeMinMajorRadiusMeters
        && left.LakeMajorRadiusMaxMeters == right.LakeMajorRadiusMaxMeters
        && left.HighlandWaterbodyWeight == right.HighlandWaterbodyWeight
        && left.MountainBiomeScoreThreshold == right.MountainBiomeScoreThreshold
        && left.HillsBiomeScoreThreshold == right.HillsBiomeScoreThreshold
        && left.OceanBathymetryAmplitudeMeters == right.OceanBathymetryAmplitudeMeters
        && left.OceanBathymetryWavelengthMeters == right.OceanBathymetryWavelengthMeters;

    private static int ComputeHash(PlanetTerrainProfile profile) =>
        HashCode.Combine(
            profile.SeaLevelMeters,
            profile.ContinentalAmplitudeMeters,
            profile.MountainAmplitudeMeters,
            profile.HillAmplitudeMeters,
            profile.BasinDepthMeters,
            profile.WaterbodyPlacementFrequency,
            profile.MountainRangeFrequency);
}
