namespace MineIT.WorldGeneration.Planet.Profiles;

/// <summary>
/// Resolved terrain feature switches for one planet. Populated at planet creation from
/// GameTuning generation-feature-flags (production) or injected in tests.
/// </summary>
public sealed record TerrainGenerationFeatureFlags
{
    public bool EnableHeightDomainWarp { get; init; } = true;
    public bool EnableHeightContinentalMacro { get; init; } = true;
    public bool EnableHeightHills { get; init; } = true;
    public bool EnableHeightBroadHills { get; init; } = true;
    public bool EnableHeightRollingHills { get; init; } = true;
    public bool EnableHeightLocalHills { get; init; } = true;
    public bool EnableHeightHillRegions { get; init; } = true;
    public bool EnableHeightHillCountry { get; init; } = true;
    public bool EnableHeightHillCountryMicroRelief { get; init; } = true;
    public bool EnableHeightSurfaceRoughness { get; init; } = true;
    public bool EnableHeightVolcanicShelfDampening { get; init; } = true;
    public bool EnableHeightProceduralMountains { get; init; } = true;
    public bool EnableHeightProceduralBasins { get; init; } = true;
    public bool EnableElevationPlacedMountains { get; init; } = true;
    public bool EnableElevationPlacedBasins { get; init; } = true;
    public bool EnableHeightSeaLevelCalibration { get; init; } = true;
    public bool EnableOceanTectonicLayout { get; init; } = true;
    public bool EnableOceanOpenWater { get; init; } = true;
    public bool EnableOceanShelfDepth { get; init; } = true;
    public bool EnableOceanSlopeDepth { get; init; } = true;
    public bool EnableOceanAbyssalPlain { get; init; } = true;
    public bool EnableOceanNearshoreSandPlain { get; init; } = true;
    public bool EnableOceanTectonicBathymetry { get; init; } = true;
    public bool EnableOceanBasinConnectivity { get; init; } = true;
    public bool EnableClimateHydrology { get; init; } = true;
    public bool EnableInlandHydrologyLakes { get; init; } = true;
    public bool EnableInlandHydrologyRivers { get; init; }
    public bool EnableSurfaceLandformBiomes { get; init; } = true;
    public bool EnableSurfaceBiomeCalibration { get; init; } = true;
    public bool EnableOceanLandform { get; init; } = true;
    public bool EnableOceanWaterMesh { get; init; } = true;
    public bool EnableDecorationForestVegetation { get; init; } = true;
    public bool EnableDecorationSurfaceRocks { get; init; } = true;

    public static TerrainGenerationFeatureFlags Default { get; } = new();

    public static TerrainGenerationFeatureFlags ContinentalOnly { get; } = new()
    {
        EnableHeightDomainWarp = true,
        EnableHeightContinentalMacro = true,
        EnableHeightHills = false,
        EnableHeightBroadHills = false,
        EnableHeightRollingHills = false,
        EnableHeightLocalHills = false,
        EnableHeightHillRegions = false,
        EnableHeightHillCountry = false,
        EnableHeightHillCountryMicroRelief = false,
        EnableHeightSurfaceRoughness = false,
        EnableHeightVolcanicShelfDampening = false,
        EnableHeightProceduralMountains = false,
        EnableHeightProceduralBasins = false,
        EnableElevationPlacedMountains = false,
        EnableElevationPlacedBasins = false,
        EnableClimateHydrology = true,
        EnableInlandHydrologyLakes = false,
        EnableInlandHydrologyRivers = false,
        EnableSurfaceLandformBiomes = false,
        EnableSurfaceBiomeCalibration = false,
        EnableDecorationForestVegetation = false,
        EnableDecorationSurfaceRocks = false,
        EnableHeightSeaLevelCalibration = true,
        EnableOceanTectonicLayout = false,
        EnableOceanOpenWater = true,
        EnableOceanBasinConnectivity = false,
        EnableOceanShelfDepth = false,
        EnableOceanSlopeDepth = false,
        EnableOceanAbyssalPlain = false,
        EnableOceanTectonicBathymetry = false,
        EnableOceanNearshoreSandPlain = false,
        EnableOceanLandform = false,
        EnableOceanWaterMesh = false,
    };

    public bool HasAnyOceanBathymetry =>
        EnableOceanShelfDepth
        || EnableOceanSlopeDepth
        || EnableOceanAbyssalPlain
        || EnableOceanTectonicBathymetry
        || EnableOceanNearshoreSandPlain;

    public bool RequiresPlacedElevationCatalog =>
        EnableElevationPlacedMountains || EnableElevationPlacedBasins;

    public TerrainGenerationFeatureFlags WithDependenciesEnforced()
    {
        var enableHeightBroadHills = EnableHeightBroadHills && EnableHeightHills;
        var enableHeightRollingHills = EnableHeightRollingHills && EnableHeightHills;
        var enableHeightLocalHills = EnableHeightLocalHills && EnableHeightHills;
        var enableHeightHillRegions = EnableHeightHillRegions && EnableHeightHills;
        var enableHeightHillCountry = EnableHeightHillCountry && enableHeightHillRegions;
        var enableHeightHillCountryMicroRelief = EnableHeightHillCountryMicroRelief && enableHeightHillCountry;
        var enableHeightVolcanicShelfDampening = EnableHeightVolcanicShelfDampening && EnableHeightHills;
        var enableHeightSeaLevelCalibration = EnableHeightSeaLevelCalibration && EnableHeightContinentalMacro;
        var enableOceanOpenWater = EnableOceanOpenWater && EnableHeightContinentalMacro && EnableClimateHydrology;
        var enableElevationPlacedBasins = EnableElevationPlacedBasins && EnableElevationPlacedMountains;
        var enableInlandHydrologyLakes = EnableInlandHydrologyLakes && EnableClimateHydrology && EnableHeightContinentalMacro;
        var enableInlandHydrologyRivers = EnableInlandHydrologyRivers && enableInlandHydrologyLakes;
        var enableOceanBasinConnectivity = EnableOceanBasinConnectivity && enableOceanOpenWater && enableElevationPlacedBasins;
        var enableSurfaceLandformBiomes = EnableSurfaceLandformBiomes && EnableClimateHydrology;
        var enableSurfaceBiomeCalibration = EnableSurfaceBiomeCalibration && enableSurfaceLandformBiomes;
        var enableDecorationForestVegetation = EnableDecorationForestVegetation && enableSurfaceLandformBiomes;
        var enableDecorationSurfaceRocks = EnableDecorationSurfaceRocks && enableSurfaceLandformBiomes;
        var enableOceanShelfDepth = EnableOceanShelfDepth && enableOceanOpenWater;
        var enableOceanSlopeDepth = EnableOceanSlopeDepth && enableOceanOpenWater;
        var enableOceanAbyssalPlain = EnableOceanAbyssalPlain && enableOceanOpenWater;
        var enableOceanNearshoreSandPlain = EnableOceanNearshoreSandPlain && enableOceanOpenWater;
        var enableOceanTectonicBathymetry = EnableOceanTectonicBathymetry && enableOceanOpenWater && EnableOceanTectonicLayout;
        var enableOceanLandform = EnableOceanLandform && enableSurfaceLandformBiomes && enableOceanOpenWater;
        var enableOceanWaterMesh = EnableOceanWaterMesh && enableOceanOpenWater;

        return this with
        {
            EnableHeightBroadHills = enableHeightBroadHills,
            EnableHeightRollingHills = enableHeightRollingHills,
            EnableHeightLocalHills = enableHeightLocalHills,
            EnableHeightHillRegions = enableHeightHillRegions,
            EnableHeightHillCountry = enableHeightHillCountry,
            EnableHeightHillCountryMicroRelief = enableHeightHillCountryMicroRelief,
            EnableHeightVolcanicShelfDampening = enableHeightVolcanicShelfDampening,
            EnableHeightSeaLevelCalibration = enableHeightSeaLevelCalibration,
            EnableOceanOpenWater = enableOceanOpenWater,
            EnableElevationPlacedBasins = enableElevationPlacedBasins,
            EnableInlandHydrologyLakes = enableInlandHydrologyLakes,
            EnableInlandHydrologyRivers = enableInlandHydrologyRivers,
            EnableOceanBasinConnectivity = enableOceanBasinConnectivity,
            EnableSurfaceLandformBiomes = enableSurfaceLandformBiomes,
            EnableSurfaceBiomeCalibration = enableSurfaceBiomeCalibration,
            EnableDecorationForestVegetation = enableDecorationForestVegetation,
            EnableDecorationSurfaceRocks = enableDecorationSurfaceRocks,
            EnableOceanShelfDepth = enableOceanShelfDepth,
            EnableOceanSlopeDepth = enableOceanSlopeDepth,
            EnableOceanAbyssalPlain = enableOceanAbyssalPlain,
            EnableOceanNearshoreSandPlain = enableOceanNearshoreSandPlain,
            EnableOceanTectonicBathymetry = enableOceanTectonicBathymetry,
            EnableOceanLandform = enableOceanLandform,
            EnableOceanWaterMesh = enableOceanWaterMesh,
        };
    }
}
