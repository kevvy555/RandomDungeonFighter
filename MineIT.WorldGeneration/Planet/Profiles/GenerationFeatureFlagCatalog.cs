namespace MineIT.WorldGeneration.Planet.Profiles;

/// <summary>
/// Ordered catalog of generation feature flags for debug UI and tooling.
/// Display keys match <c>generation-feature-flags.json</c>.
/// </summary>
public static class GenerationFeatureFlagCatalog
{
    public sealed record Entry(
        string DisplayKey,
        Func<TerrainGenerationFeatureFlags, bool> GetValue,
        Func<TerrainGenerationFeatureFlags, bool, TerrainGenerationFeatureFlags> WithValue);

    public static IReadOnlyList<Entry> All { get; } =
    [
        Create(GenerationFeatureFlagKeys.HeightDomainWarp, f => f.EnableHeightDomainWarp, (f, v) => f with { EnableHeightDomainWarp = v }),
        Create(GenerationFeatureFlagKeys.HeightContinentalMacro, f => f.EnableHeightContinentalMacro, (f, v) => f with { EnableHeightContinentalMacro = v }),
        Create(GenerationFeatureFlagKeys.HeightHills, f => f.EnableHeightHills, (f, v) => f with { EnableHeightHills = v }),
        Create(GenerationFeatureFlagKeys.HeightBroadHills, f => f.EnableHeightBroadHills, (f, v) => f with { EnableHeightBroadHills = v }),
        Create(GenerationFeatureFlagKeys.HeightRollingHills, f => f.EnableHeightRollingHills, (f, v) => f with { EnableHeightRollingHills = v }),
        Create(GenerationFeatureFlagKeys.HeightLocalHills, f => f.EnableHeightLocalHills, (f, v) => f with { EnableHeightLocalHills = v }),
        Create(GenerationFeatureFlagKeys.HeightHillRegions, f => f.EnableHeightHillRegions, (f, v) => f with { EnableHeightHillRegions = v }),
        Create(GenerationFeatureFlagKeys.HeightHillCountryBillow, f => f.EnableHeightHillCountry, (f, v) => f with { EnableHeightHillCountry = v }),
        Create(GenerationFeatureFlagKeys.HeightHillCountryMicroRelief, f => f.EnableHeightHillCountryMicroRelief, (f, v) => f with { EnableHeightHillCountryMicroRelief = v }),
        Create(GenerationFeatureFlagKeys.HeightSurfaceRoughness, f => f.EnableHeightSurfaceRoughness, (f, v) => f with { EnableHeightSurfaceRoughness = v }),
        Create(GenerationFeatureFlagKeys.HeightVolcanicShelfDampening, f => f.EnableHeightVolcanicShelfDampening, (f, v) => f with { EnableHeightVolcanicShelfDampening = v }),
        Create(GenerationFeatureFlagKeys.HeightProceduralMountains, f => f.EnableHeightProceduralMountains, (f, v) => f with { EnableHeightProceduralMountains = v }),
        Create(GenerationFeatureFlagKeys.HeightProceduralBasins, f => f.EnableHeightProceduralBasins, (f, v) => f with { EnableHeightProceduralBasins = v }),
        Create(GenerationFeatureFlagKeys.ElevationPlacedMountains, f => f.EnableElevationPlacedMountains, (f, v) => f with { EnableElevationPlacedMountains = v }),
        Create(GenerationFeatureFlagKeys.ElevationPlacedBasins, f => f.EnableElevationPlacedBasins, (f, v) => f with { EnableElevationPlacedBasins = v }),
        Create(GenerationFeatureFlagKeys.HeightSeaLevelCalibration, f => f.EnableHeightSeaLevelCalibration, (f, v) => f with { EnableHeightSeaLevelCalibration = v }),
        Create(GenerationFeatureFlagKeys.OceanTectonicLayout, f => f.EnableOceanTectonicLayout, (f, v) => f with { EnableOceanTectonicLayout = v }),
        Create(GenerationFeatureFlagKeys.OceanOpenWater, f => f.EnableOceanOpenWater, (f, v) => f with { EnableOceanOpenWater = v }),
        Create(GenerationFeatureFlagKeys.OceanShelfDepth, f => f.EnableOceanShelfDepth, (f, v) => f with { EnableOceanShelfDepth = v }),
        Create(GenerationFeatureFlagKeys.OceanSlopeDepth, f => f.EnableOceanSlopeDepth, (f, v) => f with { EnableOceanSlopeDepth = v }),
        Create(GenerationFeatureFlagKeys.OceanAbyssalPlain, f => f.EnableOceanAbyssalPlain, (f, v) => f with { EnableOceanAbyssalPlain = v }),
        Create(GenerationFeatureFlagKeys.OceanNearshoreSandPlain, f => f.EnableOceanNearshoreSandPlain, (f, v) => f with { EnableOceanNearshoreSandPlain = v }),
        Create(GenerationFeatureFlagKeys.OceanTectonicBathymetry, f => f.EnableOceanTectonicBathymetry, (f, v) => f with { EnableOceanTectonicBathymetry = v }),
        Create(GenerationFeatureFlagKeys.OceanBasinConnectivity, f => f.EnableOceanBasinConnectivity, (f, v) => f with { EnableOceanBasinConnectivity = v }),
        Create(GenerationFeatureFlagKeys.ClimateHydrology, f => f.EnableClimateHydrology, (f, v) => f with { EnableClimateHydrology = v }),
        Create(GenerationFeatureFlagKeys.InlandHydrologyLakes, f => f.EnableInlandHydrologyLakes, (f, v) => f with { EnableInlandHydrologyLakes = v }),
        Create(GenerationFeatureFlagKeys.InlandHydrologyRivers, f => f.EnableInlandHydrologyRivers, (f, v) => f with { EnableInlandHydrologyRivers = v }),
        Create(GenerationFeatureFlagKeys.SurfaceLandformBiomes, f => f.EnableSurfaceLandformBiomes, (f, v) => f with { EnableSurfaceLandformBiomes = v }),
        Create(GenerationFeatureFlagKeys.SurfaceBiomeCalibration, f => f.EnableSurfaceBiomeCalibration, (f, v) => f with { EnableSurfaceBiomeCalibration = v }),
        Create(GenerationFeatureFlagKeys.OceanLandform, f => f.EnableOceanLandform, (f, v) => f with { EnableOceanLandform = v }),
        Create(GenerationFeatureFlagKeys.OceanWaterMesh, f => f.EnableOceanWaterMesh, (f, v) => f with { EnableOceanWaterMesh = v }),
        Create(GenerationFeatureFlagKeys.DecorationForestVegetation, f => f.EnableDecorationForestVegetation, (f, v) => f with { EnableDecorationForestVegetation = v }),
        Create(GenerationFeatureFlagKeys.DecorationSurfaceRocks, f => f.EnableDecorationSurfaceRocks, (f, v) => f with { EnableDecorationSurfaceRocks = v }),
    ];

    public static Entry? TryGetByDisplayKey(string displayKey) =>
        All.FirstOrDefault(entry => entry.DisplayKey == displayKey);

    private static Entry Create(
        string displayKey,
        Func<TerrainGenerationFeatureFlags, bool> getValue,
        Func<TerrainGenerationFeatureFlags, bool, TerrainGenerationFeatureFlags> withValue) =>
        new(displayKey, getValue, withValue);
}
