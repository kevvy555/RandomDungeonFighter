namespace MineIT.WorldGeneration.Planet.Profiles;

/// <summary>
/// Test/dev-only feature-flag presets. Production new-game uses
/// <c>generation-feature-flags.json</c> via <see cref="PlanetCreateTuningMapper"/>.
/// </summary>
public static class TerrainGenerationFeatureTuning
{
    public const bool EnableHeightDomainWarp = true;
    public const bool EnableHeightContinentalMacro = true;
    public const bool EnableHeightHills = false;
    public const bool EnableHeightBroadHills = true;
    public const bool EnableHeightRollingHills = true;
    public const bool EnableHeightLocalHills = true;
    public const bool EnableHeightHillRegions = false;
    public const bool EnableHeightHillCountry = true;
    public const bool EnableHeightHillCountryMicroRelief = true;
    public const bool EnableHeightSurfaceRoughness = false;
    public const bool EnableHeightProceduralMountains = false;
    public const bool EnableHeightProceduralBasins = false;
    public const bool EnableHeightVolcanicShelfDampening = true;

    public const bool EnableHeightSeaLevelCalibration = true;
    public const bool EnableOceanTectonicLayout = true;
    public const bool EnableOceanOpenWater = true;
    public const bool EnableOceanBasinConnectivity = true;
    public const bool EnableOceanShelfDepth = true;
    public const bool EnableOceanSlopeDepth = true;
    public const bool EnableOceanAbyssalPlain = true;
    public const bool EnableOceanTectonicBathymetry = true;
    public const bool EnableOceanNearshoreSandPlain = true;
    public const bool EnableOceanLandform = true;
    public const bool EnableOceanWaterMesh = true;

    public const bool EnableElevationPlacedMountains = false;
    public const bool EnableElevationPlacedBasins = false;

    public const bool EnableClimateHydrology = false;
    public const bool EnableSurfaceLandformBiomes = true;
    public const bool EnableSurfaceBiomeCalibration = false;

    public const bool EnableDecorationForestVegetation = true;
    public const bool EnableDecorationSurfaceRocks = true;

    public static TerrainGenerationFeatureFlags Resolve() =>
        new TerrainGenerationFeatureFlags
        {
            EnableHeightDomainWarp = EnableHeightDomainWarp,
            EnableHeightContinentalMacro = EnableHeightContinentalMacro,
            EnableHeightHills = EnableHeightHills,
            EnableHeightBroadHills = EnableHeightBroadHills,
            EnableHeightRollingHills = EnableHeightRollingHills,
            EnableHeightLocalHills = EnableHeightLocalHills,
            EnableHeightHillRegions = EnableHeightHillRegions,
            EnableHeightHillCountry = EnableHeightHillCountry,
            EnableHeightHillCountryMicroRelief = EnableHeightHillCountryMicroRelief,
            EnableHeightSurfaceRoughness = EnableHeightSurfaceRoughness,
            EnableHeightProceduralMountains = EnableHeightProceduralMountains,
            EnableHeightProceduralBasins = EnableHeightProceduralBasins,
            EnableHeightVolcanicShelfDampening = EnableHeightVolcanicShelfDampening,
            EnableHeightSeaLevelCalibration = EnableHeightSeaLevelCalibration,
            EnableOceanTectonicLayout = EnableOceanTectonicLayout,
            EnableOceanOpenWater = EnableOceanOpenWater,
            EnableOceanBasinConnectivity = EnableOceanBasinConnectivity,
            EnableOceanShelfDepth = EnableOceanShelfDepth,
            EnableOceanSlopeDepth = EnableOceanSlopeDepth,
            EnableOceanAbyssalPlain = EnableOceanAbyssalPlain,
            EnableOceanTectonicBathymetry = EnableOceanTectonicBathymetry,
            EnableOceanNearshoreSandPlain = EnableOceanNearshoreSandPlain,
            EnableOceanLandform = EnableOceanLandform,
            EnableOceanWaterMesh = EnableOceanWaterMesh,
            EnableElevationPlacedMountains = EnableElevationPlacedMountains,
            EnableElevationPlacedBasins = EnableElevationPlacedBasins,
            EnableClimateHydrology = EnableClimateHydrology,
            EnableSurfaceLandformBiomes = EnableSurfaceLandformBiomes,
            EnableSurfaceBiomeCalibration = EnableSurfaceBiomeCalibration,
            EnableDecorationForestVegetation = EnableDecorationForestVegetation,
            EnableDecorationSurfaceRocks = EnableDecorationSurfaceRocks,
        }.WithDependenciesEnforced();

    public static TerrainGenerationFeatureFlags ResolveContinentalOnly() =>
        TerrainGenerationFeatureFlags.ContinentalOnly.WithDependenciesEnforced();
}
